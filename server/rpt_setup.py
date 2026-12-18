# Arma 3 RPT receiver one-step setup: writes rpt.conf, opens the firewall,
# registers autostart (Windows), starts the receiver and checks that it answers.
# usage: python rpt_setup.py [--yes] [--port N] [--dir PATH] [--discord URL] [--key K] [--no-task]
import json
import os
import secrets
import socket
import subprocess
import sys
import time
import urllib.request

BASE = os.path.dirname(os.path.abspath(__file__))
CONF = os.path.join(BASE, "rpt.conf")
SERVER = os.path.join(BASE, "rpt_server.py")
LOG = os.path.join(BASE, "rpt_server.log")
TASK = "Arma 3 RPT Receiver"
FW_RULE = "Arma 3 RPT Receiver"
IS_WIN = os.name == "nt"

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def out(s=""):
    sys.stdout.write(str(s) + "\n")
    sys.stdout.flush()


def ask(text, default=""):
    try:
        v = input(text).strip()
    except EOFError:
        v = ""
    return v or default


def arg(args, name):
    if name in args:
        i = args.index(name)
        if i + 1 < len(args):
            return args[i + 1]
    for a in args:
        if a.startswith(name + "="):
            return a.split("=", 1)[1]
    return None


def read_conf(path):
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


def port_free(port):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    try:
        s.bind(("0.0.0.0", port))
        return True
    except OSError:
        return False
    finally:
        s.close()


def is_admin():
    if not IS_WIN:
        return os.geteuid() == 0 if hasattr(os, "geteuid") else False
    try:
        import ctypes
        return bool(ctypes.windll.shell32.IsUserAnAdmin())
    except Exception:
        return False


def ping(port, key, timeout=1.0):
    try:
        u = "http://127.0.0.1:%d/rpt/%s/ping" % (port, key)
        with urllib.request.urlopen(u, timeout=timeout) as r:
            return b'"ok":true' in r.read() or b'"ok": true' in b""
    except Exception:
        return False


def wait_ping(port, key, seconds=10.0):
    t0 = time.time()
    while time.time() - t0 < seconds:
        if ping(port, key):
            return True
        time.sleep(0.4)
    return False


def ps(script, env_extra):
    env = dict(os.environ)
    env.update(env_extra)
    return subprocess.run(
        ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", script],
        env=env, capture_output=True, text=True)


def install_windows(port):
    script = r"""
$ErrorActionPreference = 'Stop'
Stop-ScheduledTask -TaskName $env:RPT_TASK -ErrorAction SilentlyContinue
Get-CimInstance Win32_Process -Filter "Name='python.exe'" | Where-Object { $_.CommandLine -like ('*' + $env:RPT_SERVER + '*') } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Sleep -Milliseconds 600
netsh advfirewall firewall delete rule name="$env:RPT_FW" | Out-Null
netsh advfirewall firewall add rule name="$env:RPT_FW" dir=in action=allow protocol=TCP localport=$env:RPT_PORT | Out-Null
$a = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument ('/c ""' + $env:RPT_PY + '" "' + $env:RPT_SERVER + '" >> "' + $env:RPT_LOG + '" 2>&1"') -WorkingDirectory $env:RPT_BASE
$t = New-ScheduledTaskTrigger -AtStartup
$t.Delay = 'PT30S'
$p = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew
Register-ScheduledTask -TaskName $env:RPT_TASK -Action $a -Trigger $t -Principal $p -Settings $s -Force | Out-Null
Start-ScheduledTask -TaskName $env:RPT_TASK
"""
    r = ps(script, {
        "RPT_TASK": TASK, "RPT_FW": FW_RULE, "RPT_PY": sys.executable,
        "RPT_SERVER": SERVER, "RPT_LOG": LOG, "RPT_BASE": BASE, "RPT_PORT": str(port),
    })
    return r.returncode == 0, ((r.stderr or r.stdout or "").strip()[:300])


def start_detached():
    # fallback without admin rights: just run the receiver in background now
    logf = open(LOG, "ab")
    kw = dict(cwd=BASE, stdout=logf, stderr=subprocess.STDOUT)
    if IS_WIN:
        kw["creationflags"] = 0x00000008 | 0x00000200  # DETACHED_PROCESS | CREATE_NEW_PROCESS_GROUP
    else:
        kw["start_new_session"] = True
    subprocess.Popen([sys.executable, SERVER], **kw)


def discord_test(url):
    try:
        payload = json.dumps({
            "content": "\u2705 Arma 3 RPT receiver is connected and ready (test message).",
            "allowed_mentions": {"parse": []},
        }, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(url, data=payload, headers={
            "Content-Type": "application/json", "User-Agent": "Arma3-RPT/1.1.0"})
        with urllib.request.urlopen(req, timeout=15) as r:
            r.read()
        return True, ""
    except Exception as e:
        return False, repr(e)


def main():
    args = sys.argv[1:]
    yes = "--yes" in args or "-y" in args
    no_task = "--no-task" in args
    old = read_conf(CONF)

    out("=======================================================")
    out("  Arma 3 RPT - receiver setup / установка приёмника")
    out("=======================================================")
    out("")

    key = arg(args, "--key") or old.get("RPT_KEY") or secrets.token_hex(10)

    port_s = arg(args, "--port") or (old.get("RPT_PORT") if not yes else None) or "8090"
    port = int(port_s)
    if not arg(args, "--port") and not yes:
        port = int(ask("Port / Порт [%d]: " % port, str(port)))
    p0 = port
    while not port_free(port) and port < 65500:
        port += 1
    if port != p0:
        out("  port %d is busy -> using %d / порт занят -> беру %d" % (p0, port, port))

    rdir = arg(args, "--dir") or old.get("RPT_DIR") or os.path.join(BASE, "uploads")
    if not arg(args, "--dir") and not yes:
        rdir = ask("Archive folder / Папка для архивов [%s]: " % rdir, rdir)
    rdir = os.path.abspath(rdir)

    discord = arg(args, "--discord")
    if discord is None:
        discord = old.get("RPT_DISCORD_WEBHOOK_URL", "")
        if not yes:
            discord = ask("Discord webhook URL (optional / необязательно, Enter = skip) [%s]: " % (discord or "skip"), discord)

    # write rpt.conf (keep any extra keys that were in the old file)
    skip = ("RPT_KEY", "RPT_PORT", "RPT_DIR", "RPT_DISCORD_WEBHOOK_URL")
    lines = [
        "# Arma 3 RPT receiver config (generated by rpt_setup.py)",
        "# env variables override these values; see README for all options",
        "RPT_KEY=" + key,
        "RPT_PORT=%d" % port,
        "RPT_DIR=" + (rdir.replace("\\", "/") if IS_WIN else rdir),
    ]
    if discord:
        lines.append("RPT_DISCORD_WEBHOOK_URL=" + discord)
    for k, v in old.items():
        if k not in skip and k not in ("RPT_KEY", "RPT_PORT", "RPT_DIR") and v:
            lines.append(k + "=" + v)
    with open(CONF, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    if not os.path.isdir(rdir):
        os.makedirs(rdir)
    out("  config written: " + CONF)

    # refresh start_receiver.bat for manual launch (oem codepage for cmd)
    bat = os.path.join(BASE, "start_receiver.bat")
    try:
        bat_text = ('@echo off\r\ncd /d "%~dp0"\r\n"%s" "%%~dp0rpt_server.py" >> "%%~dp0rpt_server.log" 2>&1\r\n'
                    % sys.executable)
        with open(bat, "w", encoding="oem" if IS_WIN else "utf-8", newline="") as f:
            f.write(bat_text)
    except Exception:
        pass

    admin = is_admin()
    use_task = IS_WIN and admin and not no_task
    if use_task:
        ok, err = install_windows(port)
        if ok:
            out("  autostart installed: task \"%s\" (ONSTART, SYSTEM) + firewall TCP %d" % (TASK, port))
        else:
            out("  WARN: autostart setup failed: " + err)
            use_task = False
    if not use_task:
        start_detached()
        if IS_WIN and not admin:
            out("  NOTE: started in background (no autostart: run setup.bat as administrator)")
        elif IS_WIN and no_task:
            out("  NOTE: started in background (--no-task)")
        else:
            out("  NOTE: started in background (configure autostart manually, see README)")

    running = wait_ping(port, key, 10.0)
    out("  receiver check (ping): %s" % ("OK" if running else "FAILED - see " + LOG))

    if discord:
        ok, err = discord_test(discord)
        out("  discord test: %s" % ("OK" if ok else "FAILED " + err))

    ips = []
    try:
        for ip in socket.gethostbyname_ex(socket.gethostname())[2]:
            if not ip.startswith("127."):
                ips.append(ip)
    except Exception:
        pass
    if not ips:
        ips = ["<server-ip>"]

    out("")
    out("-------------------------------------------------------")
    out(" DONE / ГОТОВО")
    out("-------------------------------------------------------")
    out(" Client -> Server settings / Настройки сервера:")
    for ip in ips:
        out("   Address / Адрес : http://%s:%d" % (ip, port))
    out("   Access key / Ключ : %s" % key)
    out("")
    out(" Check in browser / Проверка в браузере:")
    out("   http://%s:%d/rpt/%s/ping" % (ips[0], port, key))
    out(" Archives / Архивы : %s" % rdir)
    out(" Log / Лог         : %s" % LOG)
    out("")
    out(" Players' settings.txt (%APPDATA%\\Arma3_RPT\\settings.txt):")
    out("   url=http://%s:%d" % (ips[0], port))
    out("   key=%s" % key)
    out("   (для интернета укажи в адресе внешний IP и пробрось порт %d на роутере)" % port)
    out("")
    out(" Manual start / Запуск вручную: start_receiver.bat")
    out(" Re-run this setup any time / Перезапускать можно сколько угодно")
    return 0 if running else 1


if __name__ == "__main__":
    sys.exit(main())
