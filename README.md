# Arma 3 RPT

**Одним кликом отправляет логи Arma 3 администратору сервера.** / **One-click Arma 3 log sender.**

[Русский](#русский) · [English](#english)

---

## Русский

### Что это

Два небольших инструмента, которые работают вместе:

- **Клиент — `Arma3_RPT.exe`** (Windows 10/11, один файл ~52 КБ, нужен только встроенный .NET Framework 4.8 — устанавливать ничего не надо). Находит логи Arma 3 в `%LOCALAPPDATA%\Arma 3`, упаковывает выбранные `.rpt` / `.mdmp` / `.bidmp` в zip и отправляет на сервер приёма.
- **Приёмник — `rpt_server.py`** (Python 3.8+, только стандартная библиотека). Принимает архив частями, складывает в папку `zip` + `txt` с ником, заметкой, временем и IP.

Куда отправлять — **решает клиент**: адрес и ключ доступа задаются в окне «Настройки сервера» и запоминаются. Никаких облаков и аккаунтов: приёмник ставится на любую свою машину (ПК, VPS, сервер).

Репозиторий: `client/` — исходники клиента, `server/` — приёмник и батники, `docs/` — инструкция для игроков и картинки, `release/` — готовый `Arma3_RPT.exe`.

### Как это работает

```
Игрок                           Приёмник (ваша машина/VPS)
Arma3_RPT.exe  ──HTTP POST──▶   rpt_server.py :8090
  логи Arma 3                    ├─ /rpt/<ключ>/ping       (проверка связи)
  %LOCALAPPDATA%\Arma 3          ├─ /rpt/<ключ>/upload     (части по ≤3 МБ)
  zip + meta.txt                 └─ папка RPT_DIR\  <имя>.zip + <имя>.txt
                                   (опционально) уведомление в Telegram
```

### Шаг 1. Приёмник

#### Windows — 2 клика (проще всего)

1. Скопируй папку `server/` из репозитория (или `Arma3-RPT-server.zip` из релиза) куда угодно, например `C:\Arma3-RPT`.
2. Запусти **`setup.bat`** — он сам запросит права администратора. Дальше всё сам: найдёт Python, сгенерирует ключ доступа, выберет свободный порт (по умолчанию 8090), создаст `rpt.conf`, откроет порт в фаерволе, поставит автозапуск (задача «Arma 3 RPT Receiver», ONSTART), запустит приёмник и проверит его.
3. В конце мастер напечатает **Адрес** и **Ключ** — впиши их в клиенте в «Настройки сервера» (или раздай игрокам готовый `settings.txt`).

Повторный запуск `setup.bat` безопасен: ключ и папка берутся из `rpt.conf`, можно поменять порт/папку/webhook. Если Python не установлен — мастер подскажет ссылку (python.org, галочка «Add python.exe to PATH»). Запуск вручную: `start_receiver.bat`; снять автозапуск и правило фаервола — `uninstall.bat`.

Настройки хранятся в `rpt.conf` рядом со скриптом (`KEY=VALUE`, по строке; переменные окружения имеют приоритет над файлом):

#### Linux / VPS

```sh
RPT_KEY=my-secret-key RPT_PORT=8090 RPT_DIR=/var/logs/rpt python3 rpt_server.py
```

Пример systemd-юнита `/etc/systemd/system/arma3-rpt.service`:

```ini
[Unit]
Description=Arma 3 RPT receiver
After=network.target

[Service]
Environment=RPT_KEY=my-secret-key
Environment=RPT_PORT=8090
Environment=RPT_DIR=/var/logs/rpt
ExecStart=/usr/bin/python3 /opt/arma3-rpt/rpt_server.py
Restart=always

[Install]
WantedBy=multi-user.target
```

#### Проверка

Открой в браузере `http://<адрес>:8090/rpt/<ключ>/ping` — должно ответить `{"ok":true,"service":"arma3-rpt","ver":"1.0"}`.
Порт 8090 надо открыть в фаерволе (и пробросить на роутере, если приёмник дома).

#### Параметры приёмника (переменные окружения)

| Переменная | По умолчанию | Что задаёт |
|---|---|---|
| `RPT_HOST` | `0.0.0.0` | Интерфейс прослушивания |
| `RPT_PORT` | `8090` | Порт |
| `RPT_KEY` | — (обязателен) | Ключ в адресе `/rpt/<ключ>/…`; генерируется мастером `setup.bat` |
| `RPT_DIR` | `D:\Games\ArmA3\rpt_uploads` | Папка для архивов |
| `RPT_RATE_10M` / `RPT_RATE_DAY` | `3` / `10` | Лимит архивов с одного IP за 10 минут / в сутки (сверх — ответ 429) |
| `RPT_TG_PER_MIN` | `15` | Потолок Telegram-уведомлений в минуту |
| `RPT_RETENTION_DAYS` | `14` | Удалять архивы старше N дней (`0` — не удалять) |
| `RPT_MAX_TOTAL_MB` | `2048` | Общий объём папки; свыше — удаляются самые старые |
| `RPT_PARTS_TTL_H` | `1` | Удалять недостроенные загрузки старше N часов |
| `RPT_TG_API_URL` | — | Опционально: Bot API URL или зеркало |
| `RPT_TG_CHAT_ID` | — | Опционально: chat id для уведомлений |
| `RPT_TG_THREAD_ID` | — | Опционально: id темы форума |
| `RPT_TG_NOTIFY` | `1` | `0` — не отправлять, писать в лог (dry-run) |
| `RPT_TG_PIN_HOST` / `RPT_TG_PIN_IP` | — | Опционально: закрепить IP одного хоста внутри процесса |
| `RPT_DISCORD_WEBHOOK_URL` | — | Опционально: Discord webhook — уведомления о новых архивах |
| `RPT_DISCORD_THREAD_ID` | — | Опционально: id ветки/форума для webhook |
| `RPT_DISCORD_DETAILS` | `0` | `1` — добавлять в Discord-сообщение заметку, файл, размер и IP |

Если `RPT_TG_API_URL` и `RPT_TG_CHAT_ID` не заданы — Telegram не используется, всё работает просто как папка с архивами.

Что появится в `RPT_DIR`: `Arma3_RPT_<ник>_<дата>_<время>.zip` и рядом `Arma3_RPT_<…>.txt`:

```
file: Arma3_RPT_ivan_20261218_0136.zip
bytes: 108544
received: 2026-12-18 01:36:20
nick: Иван
note: не открывается магазин после респавна
remote: 203.0.113.5
parts: 1
```

Лог приёмника пишется в stdout (при запуске через батник — в `rpt_server.log`): строки `OK …`, `RATE-LIMIT …`, `CLEAN …`, `ERR …`.

### Шаг 2. Клиент (настройка)

1. Запусти `Arma3_RPT.exe`.
2. Внизу окна нажми **«Настройки сервера»** и впиши:
   - **Адрес сервера** — `http://<адрес приёмника>:8090` (или `https://logs.example.com`, если поставил HTTPS-прокси; схему `http://` можно не писать — допишется сама);
   - **Ключ доступа** — твой `RPT_KEY`;
   - нажми **«Проверить связь»** → должно появиться «Связь есть — сервер приёма отвечает.»;
   - **«Сохранить»**.
3. В главном окне: последний лог сессии уже отмечен, при необходимости отметь другие `.rpt` и дампы `.mdmp/.bidmp`, впиши ник и «Что случилось?» → **«ОТПРАВИТЬ RPT»** → «Готово! Архив отправлен администратору: …».

Хранится всё в `%APPDATA%\Arma3_RPT\settings.txt`:

```
nick=John
url=http://logs.example.com:8090
key=my-secret-key
lang=ru
```

- В публичной сборке адрес и ключ по умолчанию пустые: при первом запуске нажми «Настройки сервера» и впиши свои — они сохранятся в `settings.txt`.
- `lang` — `ru` или `en`; без него язык берётся из Windows. Переключается ссылкой `EN`/`RU` внизу окна.
- Можно раздать игрокам готовый `settings.txt` (положить в `%APPDATA%\Arma3_RPT\`) — тогда адрес/ключ вводить не придётся.
- Для отладки адрес/ключ можно переопределить переменными `ARMA3_RPT_URL` и `ARMA3_RPT_KEY`.

### Шаг 3. Раздать игрокам

Раздай `release/Arma3_RPT.exe` вместе с краткой инструкцией `docs/ИНСТРУКЦИЯ.md` и картинками `docs/guide_*.png`. Игроку нужно: запустить exe (Windows может спросить SmartScreen — «Подробнее» → «Выполнить в любом случае», файл без цифровой подписи), один раз ввести адрес и ключ в «Настройках сервера», затем нажимать одну кнопку.

### Уведомления: Discord или Telegram (опционально)

**Discord (проще всего):** настройки канала → Integrations → Webhooks → New Webhook → скопируй URL и задай приёмнику:

```bat
set RPT_DISCORD_WEBHOOK_URL=https://discord.com/api/webhooks/<id>/<token>
rem опционально, если это ветка форума:
set RPT_DISCORD_THREAD_ID=<id>
```

На каждый полученный архив приходит короткое оповещение «📥 RPT sent — ник» — без заметки, файла и IP (сам архив остаётся на приёмнике, в папке `RPT_DIR`). Нужны подробности (заметка, файл, размер, IP) — включи `RPT_DISCORD_DETAILS=1`. Упоминания (`@everyone` и т.п.) из текста игрока отключены (`allowed_mentions: []`), разметка экранируется. Отдельный бот и токен не нужны.

**Telegram:** при получении архива приёмник может прислать короткое сообщение в чат или тему форума:

1. Создай бота у `@BotFather` (или возьми своего), добавь его в нужный чат/группу (для темы форума — админом с правом писать).
2. Узнай `chat_id` (например, `-100…`) и при необходимости id темы (`message_thread_id`).
3. Задай переменные приёмнику:

```sh
RPT_TG_API_URL=https://api.telegram.org/bot<token>
RPT_TG_CHAT_ID=-100...
RPT_TG_THREAD_ID=123
```

Если из вашей сети `api.telegram.org` недоступен напрямую (РФ) — поставь зеркало (Cloudflare Worker / Netlify Function, пересылающее запросы в Bot API) и укажи `RPT_TG_API_URL=https://<зеркало>/<секрет>/bot<token>`. Если у хоста один из DNS-адресов зеркала недоступен — `RPT_TG_PIN_HOST=<домен>` и `RPT_TG_PIN_IP=<рабочий IP>` закрепят адрес внутри процесса приёмника.

### Протокол (для своих интеграций)

- `GET {адрес}/rpt/{ключ}/ping` → `{"ok":true,"service":"arma3-rpt","ver":"1.0"}`
- `POST {адрес}/rpt/{ключ}/upload?id=<hex>&part=<i>&total=<n>&name=<zip>&nick=<ник>&note=<текст>`, тело — кусок архива (≤ 4 МБ, `application/octet-stream`).
  Ответ на промежуточную часть: `{"ok":true,"part":i}`; на последнюю: `{"ok":true,"sent":true,"parts":n,"bytes":…,"file":"…"}`.
  При превышении лимита: `HTTP 429 {"ok":false,"error":"rate limit"}`; ошибки параметров: `400`.
- Часть нумеруется с 0, склейка — по порядку `part`.

### Антиспам и обслуживание

- на IP: 3 архива / 10 минут и 10 / сутки (сверх — 429; клиент показывает «Слишком много отправок — повторите позже.»);
- не более 15 Telegram-уведомлений в минуту (лишние пропускаются, архив сохраняется);
- архив ≤ 50 МБ; часть ≤ 4 МБ; частей ≤ 25;
- автоочистка при старте и раз в 30 минут: архивы старше 14 дней, при объёме > 2 ГБ удаляются самые старые (zip вместе с txt), недостроенные `_parts` старше 1 часа. В логе — строка `CLEAN removed=… freed_mb=…`;
- все пороги меняются переменными из таблицы выше.

### Безопасность (честно)

- `RPT_KEY` лежит в exe — это не секрет, а «отдельный адрес для своих». От мусора защищают лимиты и автоочистка, а не ключ. Если ключ утёк — просто смени `RPT_KEY` на приёмнике и раздай новый exe/настройки.
- По умолчанию приёмник слушает HTTP без шифрования. Для интернета поставьте перед ним reverse-proxy с HTTPS (nginx/caddy) и укажите в клиенте `https://…`.
- Клиент отправляет только выбранные файлы логов и `meta.txt` (ник, описание, время, ПК/ОС, список файлов). Пароли и данные Steam не отправляются.
- Exe не имеет цифровой подписи — SmartScreen будет предупреждать; это ожидаемо.

### Сборка из исходников

- Клиент: `cd client && dotnet build -c Release` (нужен .NET SDK; результат `bin/Release/net48/Arma3_RPT.exe`).
- Приёмник: `python rpt_server.py` (Python 3.8+).

### Если что-то не работает

| Симптом | Что проверить |
|---|---|
| В клиенте «Нет связи с сервером приёма…» | Открой ping-ссылку в браузере; доходит ли трафик до порта (фаервол, проброс порта), правильный ли адрес/ключ |
| Ping открывается, отправка падает | `rpt_server.log` на приёмнике: `ERR …` |
| «Слишком много отправок — повторите позже.» | Сработал лимит IP (3/10 мин, 10/сутки) — подожди |
| «Архив получился слишком большим» | Сними галочки с дампов или лишних логов (лимит 50 МБ) |
| Архив не появился в папке | Лог: `ERR too big` / `ERR missing part` / `ERR finalize` |
| У игрока пустой список логов | Игра ни разу не запускалась на этом ПК; папка логов — `%LOCALAPPDATA%\Arma 3` (ссылка «Открыть папку логов» внизу окна) |
| Не приходит уведомление в Telegram | Заданы ли `RPT_TG_API_URL` и `RPT_TG_CHAT_ID`; лог: `TG notify rpt ok` / `ERR tg notify rpt`; бот должен иметь доступ к чату/теме |
| Не приходит уведомление в Discord | Задан ли `RPT_DISCORD_WEBHOOK_URL`; лог: `discord notify rpt ok` / `ERR discord notify rpt` |

### Лицензия

MIT — см. `LICENSE`.

---

## English

### What it is

Two small tools that work together:

- **Client — `Arma3_RPT.exe`** (Windows 10/11, a single ~52 KB file; only the built-in .NET Framework 4.8 is required, nothing to install). It finds Arma 3 logs in `%LOCALAPPDATA%\Arma 3`, packs the selected `.rpt` / `.mdmp` / `.bidmp` files into a zip and uploads them to the receiving server.
- **Receiver — `rpt_server.py`** (Python 3.8+, standard library only). Accepts the archive in chunks and stores `zip` + `txt` (nick, note, time, IP) in a folder.

**The client decides where to send:** the server address and access key are set in the "Server settings" dialog and remembered. No cloud, no accounts — host the receiver anywhere (PC, VPS, server).

### How it works

```
Player                          Receiver (your machine/VPS)
Arma3_RPT.exe  ──HTTP POST──▶   rpt_server.py :8090
  Arma 3 logs                    ├─ /rpt/<key>/ping       (availability check)
  %LOCALAPPDATA%\Arma 3          ├─ /rpt/<key>/upload     (chunks ≤ 3 MB)
  zip + meta.txt                 └─ RPT_DIR\  <name>.zip + <name>.txt
                                   (optional) Telegram notification
```

### Step 1. Receiver

#### Windows — two clicks (easiest)

1. Grab the `server/` folder from the repository (or `Arma3-RPT-server.zip` from Releases) anywhere, e.g. `C:\Arma3-RPT`.
2. Run **`setup.bat`** — it asks for administrator rights once and does everything: finds Python, generates an access key, picks a free port (8090 by default), writes `rpt.conf`, opens the firewall, registers autostart (task "Arma 3 RPT Receiver", ONSTART), starts the receiver and checks it.
3. The wizard prints the **Address** and **Key** — put them into the client's "Server settings" (or ship the ready `settings.txt` to players).

Re-running `setup.bat` is safe: the key and folder are kept from `rpt.conf`; you can change port/folder/webhook. No Python? The setup tells you where to get it (python.org, tick "Add python.exe to PATH"). Manual launch: `start_receiver.bat`; remove autostart and the firewall rule: `uninstall.bat`.

Settings live in `rpt.conf` next to the script (`KEY=VALUE` lines; environment variables win over the file):

#### Linux / VPS

```sh
RPT_KEY=my-secret-key RPT_PORT=8090 RPT_DIR=/var/logs/rpt python3 rpt_server.py
```

Example systemd unit `/etc/systemd/system/arma3-rpt.service`:

```ini
[Unit]
Description=Arma 3 RPT receiver
After=network.target

[Service]
Environment=RPT_KEY=my-secret-key
Environment=RPT_PORT=8090
Environment=RPT_DIR=/var/logs/rpt
ExecStart=/usr/bin/python3 /opt/arma3-rpt/rpt_server.py
Restart=always

[Install]
WantedBy=multi-user.target
```

#### Check

Open `http://<host>:8090/rpt/<key>/ping` in a browser — it must answer `{"ok":true,"service":"arma3-rpt","ver":"1.0"}`.
Open port 8090 in your firewall (and forward it on the router if the receiver is at home).

#### Receiver environment variables

| Variable | Default | Meaning |
|---|---|---|
| `RPT_HOST` | `0.0.0.0` | Bind interface |
| `RPT_PORT` | `8090` | Port |
| `RPT_KEY` | — (required) | Key in the URL `/rpt/<key>/…`; generated by `setup.bat` |
| `RPT_DIR` | `D:\Games\ArmA3\rpt_uploads` | Where archives go |
| `RPT_RATE_10M` / `RPT_RATE_DAY` | `3` / `10` | Per-IP archive limit: per 10 minutes / per day (over → 429) |
| `RPT_TG_PER_MIN` | `15` | Telegram notifications cap per minute |
| `RPT_RETENTION_DAYS` | `14` | Delete archives older than N days (`0` — never) |
| `RPT_MAX_TOTAL_MB` | `2048` | Folder size cap; oldest archives are deleted first |
| `RPT_PARTS_TTL_H` | `1` | Delete unfinished uploads older than N hours |
| `RPT_TG_API_URL` | — | Optional: Bot API URL or mirror |
| `RPT_TG_CHAT_ID` | — | Optional: chat id for notifications |
| `RPT_TG_THREAD_ID` | — | Optional: forum topic id |
| `RPT_TG_NOTIFY` | `1` | `0` — dry run (log instead of sending) |
| `RPT_TG_PIN_HOST` / `RPT_TG_PIN_IP` | — | Optional: pin one host's IP inside the process |
| `RPT_DISCORD_WEBHOOK_URL` | — | Optional: Discord webhook — notifications about new archives |
| `RPT_DISCORD_THREAD_ID` | — | Optional: thread/forum id for the webhook |
| `RPT_DISCORD_DETAILS` | `0` | `1` — include note, file, size and IP in the Discord message |

If `RPT_TG_API_URL` and `RPT_TG_CHAT_ID` are not set, Telegram is not used and the receiver is just a folder for archives.

What appears in `RPT_DIR`: `Arma3_RPT_<nick>_<date>_<time>.zip` plus a sidecar `.txt` with nick, note, received time, remote IP, parts and size.

The receiver log goes to stdout (`rpt_server.log` when started via the .bat): `OK …`, `RATE-LIMIT …`, `CLEAN …`, `ERR …`.

### Step 2. Client (setup)

1. Run `Arma3_RPT.exe`.
2. Click **"Server settings"** at the bottom of the window and fill in:
   - **Server address** — `http://<receiver host>:8090` (or `https://logs.example.com` if you put an HTTPS proxy in front; `http://` may be omitted);
   - **Access key** — your `RPT_KEY`;
   - press **"Check connection"** → "Connection OK — the receiver responds.";
   - press **"Save"**.
3. In the main window: the latest session log is already ticked; tick other `.rpt` files and crash dumps `.mdmp/.bidmp` if needed; enter your nickname and "What happened?" → **"SEND RPT"** → "Done! Archive sent to the admin: …".

Settings live in `%APPDATA%\Arma3_RPT\settings.txt`:

```
nick=John
url=http://logs.example.com:8090
key=my-secret-key
lang=en
```

- In the public build the address and key are empty by default: on first launch open "Server settings" and enter yours — they are saved to `settings.txt`.
- `lang` is `ru` or `en`; without it the language follows Windows. It can be toggled with the `EN`/`RU` link in the footer.
- You can ship a ready `settings.txt` to your players (put it into `%APPDATA%\Arma3_RPT\`) — then they don't need to type the address/key.
- For debugging, override address/key with `ARMA3_RPT_URL` / `ARMA3_RPT_KEY` environment variables.

### Step 3. Distribute to players

Ship `release/Arma3_RPT.exe` together with the quick guide `docs/ИНСТРУКЦИЯ.md` (Russian) and the `docs/guide_*.png` pictures. The player only has to: run the exe (Windows SmartScreen may warn — "More info" → "Run anyway", the exe is unsigned), enter the address and key once in "Server settings", then press one button.

### Notifications: Discord or Telegram (optional)

**Discord (easiest):** channel settings → Integrations → Webhooks → New Webhook → copy the URL and pass it to the receiver:

```bat
set RPT_DISCORD_WEBHOOK_URL=https://discord.com/api/webhooks/<id>/<token>
rem optional, if it is a forum thread:
set RPT_DISCORD_THREAD_ID=<id>
```

Every received archive posts a short notification "📥 RPT sent — nick" — no note, file or IP (the archive itself stays on the receiver in `RPT_DIR`). Set `RPT_DISCORD_DETAILS=1` to include note, file, size and IP. Mentions (`@everyone` etc.) from player text are disabled (`allowed_mentions: []`) and markdown is escaped. No bot/token required.

**Telegram:** on every received archive the receiver can post a short message to a chat or a forum topic:

1. Create a bot via `@BotFather` (or use your own) and add it to the chat/group (for a forum topic — as an admin allowed to post).
2. Get the `chat_id` (e.g. `-100…`) and, if needed, the topic id (`message_thread_id`).
3. Provide these variables to the receiver:

```sh
RPT_TG_API_URL=https://api.telegram.org/bot<token>
RPT_TG_CHAT_ID=-100...
RPT_TG_THREAD_ID=123
```

If `api.telegram.org` is not reachable directly from your network, use a Bot API mirror (a Cloudflare Worker / Netlify Function forwarding requests to the Bot API) and set `RPT_TG_API_URL=https://<mirror>/<secret>/bot<token>`. If one of the mirror's DNS addresses is unreachable — `RPT_TG_PIN_HOST=<domain>` and `RPT_TG_PIN_IP=<working IP>` pin it inside the receiver process.

### Protocol (for your own integrations)

- `GET {base}/rpt/{key}/ping` → `{"ok":true,"service":"arma3-rpt","ver":"1.0"}`
- `POST {base}/rpt/{key}/upload?id=<hex>&part=<i>&total=<n>&name=<zip>&nick=<nick>&note=<text>` with the archive chunk as body (≤ 4 MB, `application/octet-stream`).
  Intermediate reply: `{"ok":true,"part":i}`; final reply: `{"ok":true,"sent":true,"parts":n,"bytes":…,"file":"…"}`.
  Rate limit: `HTTP 429 {"ok":false,"error":"rate limit"}`; bad parameters: `400`.
- Parts are numbered from 0 and are concatenated in `part` order.

### Anti-spam and maintenance

- per IP: 3 archives / 10 minutes and 10 / day (over → 429; the client shows "Too many uploads — please try again later.");
- max 15 Telegram notifications per minute (extra ones are skipped, the archive is kept);
- archive ≤ 50 MB; chunk ≤ 4 MB; parts ≤ 25;
- auto-cleanup on start and every 30 minutes: archives older than 14 days, and when total size exceeds 2 GB the oldest ones are removed (zip together with txt), unfinished `_parts` older than 1 hour. Log line: `CLEAN removed=… freed_mb=…`;
- every threshold is configurable via the env vars above.

### Security (honestly)

- `RPT_KEY` is embedded in the exe — it is not a secret, just a dedicated URL for your community. Abuse is limited by rate limits and cleanup, not by the key. If the key leaks — change `RPT_KEY` on the receiver and ship new settings.
- By default the receiver listens on plain HTTP. For internet exposure put a TLS reverse proxy (nginx/caddy) in front and use `https://…` in the client.
- The client sends only the selected log files and `meta.txt` (nick, note, time, PC/OS, file list). Passwords and Steam data are never sent.
- The exe is unsigned — SmartScreen will warn; that is expected.

### Build from source

- Client: `cd client && dotnet build -c Release` (.NET SDK required; output `bin/Release/net48/Arma3_RPT.exe`).
- Receiver: `python rpt_server.py` (Python 3.8+).

### Troubleshooting

| Symptom | Check |
|---|---|
| Client says "Cannot reach the receiving server…" | Open the ping URL in a browser; is the port reachable (firewall, port forward)? Are the address/key right? |
| Ping works, upload fails | `rpt_server.log` on the receiver: `ERR …` |
| "Too many uploads — please try again later." | Per-IP rate limit hit (3/10 min, 10/day) — wait |
| "Archive is too big" | Untick crash dumps or extra logs (50 MB limit) |
| No archive in the folder | Log: `ERR too big` / `ERR missing part` / `ERR finalize` |
| Player's log list is empty | The game has never run on this PC; logs live in `%LOCALAPPDATA%\Arma 3` ("Open logs folder" link at the bottom of the window) |
| No Telegram notification | Are `RPT_TG_API_URL` and `RPT_TG_CHAT_ID` set? Log: `TG notify rpt ok` / `ERR tg notify rpt`; the bot must have access to the chat/topic |
| No Discord notification | Is `RPT_DISCORD_WEBHOOK_URL` set? Log: `discord notify rpt ok` / `ERR discord notify rpt` |

### License

MIT — see `LICENSE`.
