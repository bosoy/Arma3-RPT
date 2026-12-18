using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arma3Rpt
{
    static class Loc
    {
        public static string Lang = "ru";

        static readonly Dictionary<string, string[]> Map = new Dictionary<string, string[]>
        {
            {"title", new[]{"Arma 3 RPT — отправка логов", "Arma 3 RPT — log sender"}},
            {"subtitle", new[]{"Отправка логов Arma 3 администратору сервера", "Send Arma 3 logs to your server admin"}},
            {"logs_title", new[]{"Логи Arma 3", "Arma 3 logs"}},
            {"refresh", new[]{"Обновить", "Refresh"}},
            {"hint_default", new[]{"Отмечен последний лог сессии. Дампы (.mdmp/.bidmp) прикладывайте только при вылете.", "Latest session log is pre-selected. Attach dumps (.mdmp/.bidmp) only after a crash."}},
            {"nick", new[]{"Ваш ник на сервере", "In-game nickname"}},
            {"note", new[]{"Что случилось? (необязательно)", "What happened? (optional)"}},
            {"send", new[]{"ОТПРАВИТЬ RPT", "SEND RPT"}},
            {"sending", new[]{"ОТПРАВЛЯЮ…", "SENDING…"}},
            {"open_logs", new[]{"Открыть папку логов", "Open logs folder"}},
            {"settings_link", new[]{"Настройки сервера", "Server settings"}},
            {"status_none", new[]{"Логи Arma 3 не найдены в {0}", "No Arma 3 logs found in {0}"}},
            {"status_found", new[]{"Найдено файлов: {0}. Отметьте нужные и нажмите «Отправить RPT».", "Files found: {0}. Tick what you need and press «Send RPT»."}},
            {"hint_selected", new[]{"Выбрано файлов: {0}, размер: {1}", "Selected files: {0}, size: {1}"}},
            {"st_zipping", new[]{"Архивирую {0} файл(ов)…", "Zipping {0} file(s)…"}},
            {"st_sending", new[]{"Отправляю… часть {0}/{1}", "Uploading… part {0}/{1}"}},
            {"st_done", new[]{"Готово! Архив отправлен администратору: {0} ({1}, частей: {2}).", "Done! Archive sent to the admin: {0} ({1}, parts: {2})."}},
            {"st_not_sent", new[]{"Не отправлено: {0}", "Not sent: {0}"}},
            {"st_error", new[]{"Ошибка: {0}", "Error: {0}"}},
            {"err_timeout", new[]{"Сервер не ответил вовремя. Проверьте интернет и попробуйте ещё раз.", "The server did not respond in time. Check your internet and try again."}},
            {"err_conn", new[]{"Нет связи с сервером приёма. Проверьте интернет и попробуйте ещё раз.", "Cannot reach the receiving server. Check your internet and try again."}},
            {"err_ratelimit", new[]{"Слишком много отправок — повторите позже.", "Too many uploads — please try again later."}},
            {"server_prefix", new[]{"сервер: {0}", "server: {0}"}},
            {"server_no_confirm", new[]{"сервер не подтвердил отправку: {0}", "server did not confirm: {0}"}},
            {"send_done", new[]{"Готово", "Done"}},
            {"archive_too_big", new[]{"Архив получился слишком большим ({0} МБ при лимите {1} МБ). Снимите галочки с крупных файлов или дампов.", "Archive is too big ({0} MB, limit {1} MB). Untick large files or dumps."}},
            {"no_files", new[]{"Не выбрано ни одного файла.", "No files selected."}},
            {"msg_pick", new[]{"Отметьте хотя бы один файл в списке.", "Tick at least one file in the list."}},
            {"msg_need_settings", new[]{"Сначала укажите адрес сервера и ключ доступа в «Настройках сервера».", "Set the server address and access key in «Server settings» first."}},
            {"msg_folder_missing", new[]{"Папка не найдена: {0}", "Folder not found: {0}"}},
            {"status_settings_saved", new[]{"Настройки сервера сохранены: {0}", "Server settings saved: {0}"}},
            {"unit_mb", new[]{"МБ", "MB"}},
            {"unit_kb", new[]{"КБ", "KB"}},
            {"unit_b", new[]{"Б", "B"}},
            {"st_title", new[]{"Arma 3 RPT — настройки сервера", "Arma 3 RPT — server settings"}},
            {"st_head", new[]{"Настройки сервера", "Server settings"}},
            {"st_sub", new[]{"Куда программа отправляет логи: адрес и ключ доступа", "Where logs are sent: server address and access key"}},
            {"st_url", new[]{"Адрес сервера", "Server address"}},
            {"st_url_hint", new[]{"например: http://your-server:8090 или https://logs.example.com", "e.g. http://your-host:8090 or https://logs.example.com"}},
            {"st_key", new[]{"Ключ доступа", "Access key"}},
            {"st_key_hint", new[]{"выдаёт администратор сервера (в приёмнике это RPT_KEY)", "given by your server admin (RPT_KEY on the receiver)"}},
            {"st_help", new[]{"Адрес и ключ можно проверить кнопкой «Проверить связь».", "Use the «Check connection» button to test the address and key."}},
            {"st_check", new[]{"Проверить связь", "Check connection"}},
            {"st_save", new[]{"Сохранить", "Save"}},
            {"st_cancel", new[]{"Отмена", "Cancel"}},
            {"st_checking", new[]{"Проверяю связь…", "Checking connection…"}},
            {"st_ok", new[]{"Связь есть — сервер приёма отвечает.", "Connection OK — the receiver responds."}},
            {"st_fail", new[]{"Нет связи: {0}", "No connection: {0}"}},
            {"st_fill", new[]{"Заполните адрес сервера и ключ доступа.", "Fill in the server address and access key."}},
            {"ping_bad", new[]{"сервер ответил: {0}", "server replied: {0}"}},
            {"ping_timeout", new[]{"сервер не ответил вовремя", "the server did not respond in time"}},
            {"ping_noconn", new[]{"нет связи: {0}", "no connection: {0}"}}
        };

        public static string T(string key)
        {
            string[] v;
            if (Map.TryGetValue(key, out v)) return Lang == "en" ? v[1] : v[0];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static string Detect()
        {
            try
            {
                return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant() == "ru" ? "ru" : "en";
            }
            catch { return "ru"; }
        }
    }
}
