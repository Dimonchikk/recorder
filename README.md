<div align="center">

<img src="assets/icon-256.png" width="128" alt="RPA Recorder">

# RPA Recorder

**Як людина працює → готовий сценарій для автоматизації.**<br>
Кліки мишею, назва активного вікна і скрін на кожен клік — у зручний JSON і PNG.<br>
Один маленький exe: без встановлення, без PowerShell і без зайвих файлів.<br>
Клавіатура не записується — паролі й листування нікуди не потрапляють.

[![Build](https://img.shields.io/github/actions/workflow/status/Dimonchikk/recorder/build.yml?branch=main&label=Build&logo=github)](https://github.com/Dimonchikk/recorder/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Dimonchikk/recorder?label=Release&color=4c1)](https://github.com/Dimonchikk/recorder/releases/latest)
[![License](https://img.shields.io/badge/License-MIT-2ea44f)](LICENSE)
[![Завантажень](https://img.shields.io/github/downloads/Dimonchikk/recorder/total?label=%D0%97%D0%B0%D0%B2%D0%B0%D0%BD%D1%82%D0%B0%D0%B6%D0%B5%D0%BD%D1%8C&color=2ea44f)](https://github.com/Dimonchikk/recorder/releases)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4)
![C# .NET Framework](https://img.shields.io/badge/C%23-.NET%20Framework%204-512bd4?logo=dotnet)
![Розмір](https://img.shields.io/badge/%D0%A0%D0%BE%D0%B7%D0%BC%D1%96%D1%80-~50%20KB-ff3b30)

### [⬇️ Завантажити останній реліз](https://github.com/Dimonchikk/recorder/releases/latest) · [Встановлення](#-встановлення) · [Можливості](#-можливості) · [Збірка](#%EF%B8%8F-збірка-й-реліз) · [Сайт](https://dimonchikk.github.io/recorder/)

</div>

---

## ✨ Можливості

| | |
|---|---|
| 🖱️ **Кліки з координатами** | ліва, права й середня кнопка; точні координати навіть із масштабом екрана 125–150% |
| 📸 **Скрін на кожен клік** | знімок усіх моніторів у PNG у момент кліку |
| 🪟 **Назва вікна** | для кожної події — заголовок активного вікна, видно, в якій програмі був клік |
| ⌨️ **Без клавіатури** | натиснуті клавіші не записуються взагалі |
| 👁️ **Завжди видно** | запис стартує тільки після кнопки «Почати запис», поки він іде — іконка в треї |
| 🔄 **Перевірка оновлень** | якщо на GitHub є новіша версія, у вікні й у меню треї з'являється «Доступне оновлення» |
| 🚀 **Автозапуск** | вмикається сам при першому запуску; якщо exe перемістили — тихо пропускається |
| 🗑️ **Видалення в один клік** | прибирає exe й автозапуск, записи зі скрінами залишаються |

## 🚀 Встановлення

1. **Завантаж** `Recorder.exe` з [останнього релізу](https://github.com/Dimonchikk/recorder/releases/latest) і поклади в постійну папку, наприклад `Документи\Recorder`.
2. **Запусти** один раз — увімкнеться автозапуск і відкриється вікно «Запис дій».
3. **«Почати запис»** — вікно сховається, у треї (стрілочка біля годинника) з'явиться іконка.
4. **Зупинити:** правий клік по іконці → «Зупинити запис», подвійний клік по іконці або <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Q</kbd>.

> [!TIP]
> Windows SmartScreen може показати «Невідомий видавець» — це тому, що exe без цифрового підпису.
> Натисни **Докладніше → Однаково запустити**.

Друга копія не запуститься, якщо рекордер уже працює.

## 📂 Що виходить на виході

Кожен запис — окрема папка `record_ДАТА_ЧАС\` поруч із програмою:

```
record_20261209_181500\
├── events.jsonl        ← по рядку JSON на подію
└── screenshots\
    ├── 181503_384_click.png
    └── ...
```

```json
{"type":"session_start","session":"20261209_181500","t":"2026-12-09T18:15:00.12+02:00","window":"Запис дій"}
{"type":"click","button":"left","x":812,"y":447,"shot":"181503_384_click.png","t":"2026-12-09T18:15:03.38+02:00","window":"Нова вкладка - Google Chrome"}
{"type":"session_end","t":"2026-12-09T18:21:40.00+02:00","window":"…"}
```

## 🗑️ Видалення

- у стартовому вікні — посилання **«Видалити програму»** (зліва внизу);
- або під час запису: правий клік по іконці в треї → **«Видалити програму»**.

Видаляється лише `Recorder.exe` і автозапуск. Папки `record_…` зі скрінами залишаються.
Вимкнути **тільки** автозапуск: <kbd>Win</kbd>+<kbd>R</kbd> → `shell:startup` → видали `recorder_autostart.vbs`.

## 🛠️ Збірка й реліз

**Локально на Windows** — нічого ставити не треба, компілятор є в .NET Framework:

```bat
build.bat
```
→ `dist\Recorder.exe`

**GitHub Actions:**

- кожен push у `main` збирає exe (Actions → артефакт `Recorder`);
- новий реліз:
  1. підніми `VERSION` у [`src/Recorder.cs`](src/Recorder.cs) і додай розділ у [`CHANGES.md`](CHANGES.md);
  2. Actions → **Build & Draft Release** → **Run workflow** → версія (напр. `1.2.0`);
  3. workflow перевірить версію, збере exe й створить **чернетку** релізу — натисни **Publish release**;
- після публікації [`telegram.yml`](.github/workflows/telegram.yml) шле пост у Telegram
  (секрети `TELEGRAM_BOT_TOKEN`, `TELEGRAM_CHAT_ID`; без них крок пропускається).

## 📁 Структура

```
src/Recorder.cs          код програми
assets/recorder.ico      іконка (вшивається в exe)
docs/                    сайт (GitHub Pages)
build.bat                локальна збірка
CHANGES.md               історія змін
LICENSE                  MIT
powershell/              стара версія на PowerShell
```


## 📄 Ліцензія

[MIT](LICENSE) © 2026 Dmytro Brychnik

<div align="center">
<sub>Зроблено для автоматизації рутини · <a href="https://dimonchikk.github.io/recorder/">dimonchikk.github.io/recorder</a></sub>
</div>
