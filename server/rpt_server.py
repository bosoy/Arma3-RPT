# arma 3 rpt receiver, pure stdlib, python 3.8 compatible
import json
import os
import re
import socket
import sys
import threading
import time
import urllib.parse
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs

def _load_conf():
    # optional rpt.conf (KEY=VALUE lines) next to this script: env vars win over it
    path = os.environ.get("RPT_CONF", "")
    if not path:
        path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "rpt.conf")
    conf = {}
    try:
        with open(path, "r", encoding="utf-8-sig") as f:
            for line in f:
                line = line.strip()
                if not line or line.startswith("#") or "=" not in line:
                    continue
                k, v = line.split("=", 1)
                conf[k.strip().upper()] = v.strip()
    except OSError:
        pass
    return conf


_CONF = _load_conf()


def _cfg(name, default=""):
    v = os.environ.get(name)
    if v is None or v == "":
        v = _CONF.get(name, default)
    return v


HOST = _cfg("RPT_HOST", "0.0.0.0")
PORT = int(_cfg("RPT_PORT", "8090"))
KEY = _cfg("RPT_KEY", "")
DIR = _cfg("RPT_DIR", "D:\\Games\\ArmA3\\rpt_uploads")
MAX_PART = 4 * 1024 * 1024
MAX_PARTS = 25
MAX_BYTES = 50 * 1024 * 1024
PARTS_DIR = os.path.join(DIR, "_parts")
LOCK = threading.Lock()

# anti-spam: per-ip archive limits, tg notify cap, storage retention
RATE_10M = int(_cfg("RPT_RATE_10M", "3"))
RATE_DAY = int(_cfg("RPT_RATE_DAY", "10"))
TG_PER_MIN = int(_cfg("RPT_TG_PER_MIN", "15"))
RETENTION_DAYS = float(_cfg("RPT_RETENTION_DAYS", "14"))
MAX_TOTAL_MB = float(_cfg("RPT_MAX_TOTAL_MB", "2048"))
PARTS_TTL = float(_cfg("RPT_PARTS_TTL_H", "1")) * 3600

RATE_LOCK = threading.Lock()
RATE = {}  # ip -> list of unix ts of accepted archives (24h window)
RATE_LASTLOG = {}
TG_LOCK = threading.Lock()
TG_SENT = []

# optional telegram notify (any bot api / mirror):
#   RPT_TG_API_URL   https://<mirror>/<secret>/bot<token>  or  https://api.telegram.org/bot<token>
#   RPT_TG_CHAT_ID   chat id (e.g. -100...)
#   RPT_TG_THREAD_ID forum topic thread id (optional)
#   RPT_TG_NOTIFY=0  dry run: log instead of sending
#   RPT_TG_PIN_HOST / RPT_TG_PIN_IP  optional dns pin for one host inside this process
TG_API_URL = _cfg("RPT_TG_API_URL", "").strip()
TG_CHAT_ID = _cfg("RPT_TG_CHAT_ID", "").strip()
TG_THREAD_ID = _cfg("RPT_TG_THREAD_ID", "").strip()
TG_WANT = _cfg("RPT_TG_NOTIFY", "1") != "0"
TG_ENABLED = bool(TG_API_URL and TG_CHAT_ID)

# optional discord webhook notify (simplest for international communities):
#   RPT_DISCORD_WEBHOOK_URL  https://discord.com/api/webhooks/<id>/<token>
#   RPT_DISCORD_THREAD_ID    optional thread id (forum channel)
#   RPT_DISCORD_DETAILS=1    include note/file/IP in the message (default: just "RPT sent — nick")
DISCORD_WEBHOOK_URL = _cfg("RPT_DISCORD_WEBHOOK_URL", "").strip()
DISCORD_THREAD_ID = _cfg("RPT_DISCORD_THREAD_ID", "").strip()
DISCORD_DETAILS = _cfg("RPT_DISCORD_DETAILS", "0") == "1"

_pin_host = _cfg("RPT_TG_PIN_HOST", "").strip()
_pin_ip = _cfg("RPT_TG_PIN_IP", "").strip()
if _pin_host and _pin_ip:
    _orig_gai = socket.getaddrinfo

    def _gai(host, port, *a, **k):
        if host == _pin_host:
            return [(socket.AF_INET, socket.SOCK_STREAM, socket.IPPROTO_TCP, "", (_pin_ip, port))]
        return _orig_gai(host, port, *a, **k)

    socket.getaddrinfo = _gai


def html_esc(s):
    return str(s).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def tg_bucket_ok():
    now = time.time()
    with TG_LOCK:
        while TG_SENT and now - TG_SENT[0] > 60:
            TG_SENT.pop(0)
        if len(TG_SENT) >= TG_PER_MIN:
            return False
        TG_SENT.append(now)
        return True


def tg_notify_rpt(file_name, size, parts, nick, note, remote):
    if not TG_ENABLED:
        return
    if not TG_WANT:
        log("TG dry: rpt %s nick=%s" % (file_name, nick))
        return
    if not tg_bucket_ok():
        log("RATE-LIMIT tg notify skipped (cap %d/min)" % TG_PER_MIN)
        return
    try:
        lines = ["\U0001F4E5 <b>RPT \u043e\u0442\u043f\u0440\u0430\u0432\u043b\u0435\u043d</b>"]
        who = html_esc(nick) if nick else "\u0431\u0435\u0437\u044b\u043c\u044f\u043d\u043d\u044b\u0439"
        if note:
            lines.append("<b>%s</b> \u2014 %s" % (who, html_esc(note)))
        else:
            lines.append("<b>%s</b>" % who)
        lines.append("\U0001F4C4 <code>%s</code> \u00b7 %.2f \u041c\u0411 \u00b7 \u0447\u0430\u0441\u0442\u0435\u0439: %d" % (
            html_esc(file_name), size / 1048576.0, parts))
        lines.append("\U0001F310 %s" % html_esc(remote))
        fields = {
            "chat_id": TG_CHAT_ID,
            "text": "\n".join(lines),
            "parse_mode": "HTML",
            "disable_web_page_preview": "true",
        }
        if TG_THREAD_ID:
            fields["message_thread_id"] = TG_THREAD_ID
        data = urllib.parse.urlencode(fields).encode("utf-8")
        req = urllib.request.Request(TG_API_URL + "/sendMessage", data=data)
        with urllib.request.urlopen(req, timeout=20) as resp:
            j = json.loads(resp.read().decode("utf-8"))
        if not j.get("ok"):
            log("ERR tg notify rpt: %s" % (j,))
        else:
            log("TG notify rpt ok")
    except Exception as e:
        log("ERR tg notify rpt: %r" % (e,))

def dc_esc(s):
    return re.sub(r"([\\*_~`|>])", r"\\\1", str(s))


def dc_notify_rpt(file_name, size, parts, nick, note, remote):
    if not DISCORD_WEBHOOK_URL:
        return
    if not tg_bucket_ok():
        log("RATE-LIMIT discord notify skipped (cap %d/min)" % TG_PER_MIN)
        return
    try:
        lines = ["📥 **RPT sent**" + (" — **%s**" % dc_esc(nick) if nick else "")]
        if DISCORD_DETAILS:
            if note:
                lines.append(dc_esc(note))
            lines.append("📄 `%s` · %.2f MB · parts: %d" % (file_name, size / 1048576.0, parts))
            lines.append("🌐 %s" % dc_esc(remote))
        payload = {
            "content": "\n".join(lines)[:1900],
            "allowed_mentions": {"parse": []},
        }
        if DISCORD_THREAD_ID:
            payload["thread_id"] = DISCORD_THREAD_ID
        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(DISCORD_WEBHOOK_URL, data=data,
                                     headers={"Content-Type": "application/json", "User-Agent": "Arma3-RPT/1.1.0"})
        with urllib.request.urlopen(req, timeout=20) as resp:
            resp.read()
        log("discord notify rpt ok")
    except Exception as e:
        log("ERR discord notify rpt: %r" % (e,))


try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def log(msg):
    sys.stdout.write(time.strftime("%Y-%m-%d %H:%M:%S ") + msg + "\n")
    sys.stdout.flush()


def send_json(handler, status, obj):
    body = json.dumps(obj, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    handler.send_response(status)
    handler.send_header("Content-Type", "application/json; charset=utf-8")
    handler.send_header("Cache-Control", "no-store")
    handler.send_header("Content-Length", str(len(body)))
    handler.end_headers()
    handler.wfile.write(body)


def clean_name(s):
    s = re.sub(r"[^A-Za-z0-9._-]+", "_", s or "")
    s = s.strip("._") or "rpt"
    return s[-80:]


def one_line(s):
    return (s or "").replace("\r", " ").replace("\n", " ")[:300]


def rate_allowed(ip, record=False):
    now = time.time()
    with RATE_LOCK:
        if len(RATE) > 5000:
            for k in list(RATE.keys()):
                if not RATE[k] or now - RATE[k][-1] > 86400:
                    del RATE[k]
                    RATE_LASTLOG.pop(k, None)
        lst = [t for t in RATE.get(ip, []) if now - t < 86400]
        over10 = sum(1 for t in lst if now - t < 600)
        ok = over10 < RATE_10M and len(lst) < RATE_DAY
        if ok and record:
            lst.append(now)
            RATE[ip] = lst
        if not ok:
            if now - RATE_LASTLOG.get(ip, 0) > 60:
                RATE_LASTLOG[ip] = now
                log("RATE-LIMIT ip=%s last10m=%d day=%d" % (ip, over10, len(lst)))
        return ok


def remove_parts(uid, total):
    for i in range(total):
        try:
            os.remove(os.path.join(PARTS_DIR, "%s_%d.part" % (uid, i)))
        except OSError:
            pass


def _del_pair(p):
    for q in (p, p[:-4] + ".txt"):
        try:
            os.remove(q)
        except OSError:
            pass


def cleanup_storage():
    now = time.time()
    try:
        if os.path.isdir(PARTS_DIR):
            for fn in os.listdir(PARTS_DIR):
                p = os.path.join(PARTS_DIR, fn)
                try:
                    if os.path.isfile(p) and now - os.path.getmtime(p) > PARTS_TTL:
                        os.remove(p)
                except OSError:
                    pass
    except OSError:
        pass
    try:
        zips = []
        for fn in os.listdir(DIR):
            if not fn.lower().endswith(".zip"):
                continue
            p = os.path.join(DIR, fn)
            try:
                st = os.stat(p)
            except OSError:
                continue
            zips.append([st.st_mtime, st.st_size, p])
        removed = 0
        freed = 0
        keep = []
        max_age = RETENTION_DAYS * 86400
        for mt, sz, p in sorted(zips):
            if RETENTION_DAYS > 0 and now - mt > max_age:
                removed += 1
                freed += sz
                _del_pair(p)
            else:
                keep.append([mt, sz, p])
        total = sum(x[1] for x in keep)
        cap = int(MAX_TOTAL_MB * 1048576)
        for mt, sz, p in sorted(keep):
            if total <= cap:
                break
            removed += 1
            freed += sz
            total -= sz
            _del_pair(p)
        if removed:
            log("CLEAN removed=%d freed_mb=%.1f" % (removed, freed / 1048576.0))
    except Exception as e:
        log("ERR cleanup: %r" % (e,))


def cleanup_loop():
    while True:
        time.sleep(1800)
        cleanup_storage()


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def handle(self):
        # keep-alive clients drop the socket after the response: not an error
        try:
            BaseHTTPRequestHandler.handle(self)
        except (ConnectionResetError, BrokenPipeError, TimeoutError):
            pass

    def log_message(self, fmt, *args):
        pass

    def do_GET(self):
        seg = [s for s in urlparse(self.path).path.split("/") if s]
        if len(seg) == 3 and seg[0] == "rpt" and seg[1] == KEY and seg[2] == "ping":
            send_json(self, 200, {"ok": True, "service": "arma3-rpt", "ver": "1.0"})
        else:
            send_json(self, 404, {"ok": False, "error": "not found"})

    def do_POST(self):
        u = urlparse(self.path)
        seg = [s for s in u.path.split("/") if s]
        if not (len(seg) == 3 and seg[0] == "rpt" and seg[1] == KEY and seg[2] == "upload"):
            self.close_connection = True
            send_json(self, 404, {"ok": False, "error": "not found"})
            return
        q = parse_qs(u.query)

        def qs(name, default=""):
            v = q.get(name)
            return v[0] if v else default

        uid = re.sub(r"[^a-f0-9]", "", qs("id").lower())[:40]
        try:
            part = int(qs("part", "-1"))
            total = int(qs("total", "0"))
            clen = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            self.close_connection = True
            send_json(self, 400, {"ok": False, "error": "bad params"})
            return
        if (len(uid) < 8 or total < 1 or total > MAX_PARTS or part < 0 or part >= total
                or clen <= 0 or clen > MAX_PART):
            self.close_connection = True
            send_json(self, 400, {"ok": False, "error": "bad params"})
            return
        data = bytearray()
        remaining = clen
        while remaining > 0:
            chunk = self.rfile.read(min(65536, remaining))
            if not chunk:
                break
            data.extend(chunk)
            remaining -= len(chunk)
        if len(data) != clen:
            self.close_connection = True
            send_json(self, 400, {"ok": False, "error": "short body"})
            return
        ip = self.client_address[0]
        if part == 0 and not rate_allowed(ip):
            self.close_connection = True
            send_json(self, 429, {"ok": False, "error": "rate limit"})
            return
        with LOCK:
            try:
                if not os.path.isdir(PARTS_DIR):
                    os.makedirs(PARTS_DIR)
                with open(os.path.join(PARTS_DIR, "%s_%d.part" % (uid, part)), "wb") as f:
                    f.write(data)
            except Exception as e:
                log("ERR save part: %r" % (e,))
                send_json(self, 500, {"ok": False, "error": "disk error"})
                return
        if part != total - 1:
            send_json(self, 200, {"ok": True, "part": part})
            return
        if not rate_allowed(ip, record=True):
            remove_parts(uid, total)
            send_json(self, 429, {"ok": False, "error": "rate limit"})
            return
        result = self.finalize(uid, total, qs("name", "rpt.zip"), qs("nick", ""), qs("note", ""))
        if result is None:
            send_json(self, 500, {"ok": False, "error": "finalize failed"})
        else:
            notice = result.pop("_notice", None)
            send_json(self, 200, result)
            if notice:
                tg_notify_rpt(*notice)
                dc_notify_rpt(*notice)

    def finalize(self, uid, total, name, nick, note):
        with LOCK:
            chunks = []
            size = 0
            for i in range(total):
                p = os.path.join(PARTS_DIR, "%s_%d.part" % (uid, i))
                if not os.path.isfile(p):
                    log("ERR missing part %s %d" % (uid, i))
                    return None
                with open(p, "rb") as f:
                    b = f.read()
                chunks.append(b)
                size += len(b)
            if size > MAX_BYTES:
                for i in range(total):
                    try:
                        os.remove(os.path.join(PARTS_DIR, "%s_%d.part" % (uid, i)))
                    except OSError:
                        pass
                log("ERR too big %s %d" % (uid, size))
                return None
            base = clean_name(name or "rpt.zip")
            if not base.lower().endswith(".zip"):
                base += ".zip"
            final = os.path.join(DIR, base)
            n = 1
            while os.path.exists(final):
                n += 1
                final = os.path.join(DIR, "%s_%d.zip" % (base[:-4], n))
            nick = one_line(nick)
            note = one_line(note)
            try:
                with open(final, "wb") as f:
                    for b in chunks:
                        f.write(b)
                meta = [
                    "file: " + os.path.basename(final),
                    "bytes: %d" % size,
                    "received: " + time.strftime("%Y-%m-%d %H:%M:%S"),
                    "nick: " + nick,
                    "note: " + note,
                    "remote: %s" % self.client_address[0],
                    "parts: %d" % total,
                ]
                with open(final[:-4] + ".txt", "w", encoding="utf-8") as f:
                    f.write("\r\n".join(meta) + "\r\n")
                for i in range(total):
                    try:
                        os.remove(os.path.join(PARTS_DIR, "%s_%d.part" % (uid, i)))
                    except OSError:
                        pass
            except Exception as e:
                log("ERR finalize: %r" % (e,))
                return None
            log("OK %s bytes=%d parts=%d nick=%s note=%s remote=%s" % (
                os.path.basename(final), size, total, nick, note, self.client_address[0]))
            return {
                "ok": True, "sent": True, "parts": total, "bytes": size, "file": os.path.basename(final),
                "_notice": (os.path.basename(final), size, total, nick, note, self.client_address[0]),
            }


def main():
    if not KEY:
        log("ERROR: RPT_KEY is not set: run setup.bat or put RPT_KEY=... into rpt.conf / env")
        sys.exit(2)
    if not os.path.isdir(DIR):
        os.makedirs(DIR)
    if not os.path.isdir(PARTS_DIR):
        os.makedirs(PARTS_DIR)
    cleanup_storage()
    th = threading.Thread(target=cleanup_loop)
    th.daemon = True
    th.start()
    srv = ThreadingHTTPServer((HOST, PORT), Handler)
    srv.daemon_threads = True
    log("arma3 rpt receiver listening on %s:%d dir=%s limits: %d/10m %d/day" % (
        HOST, PORT, DIR, RATE_10M, RATE_DAY))
    srv.serve_forever()


if __name__ == "__main__":
    main()
