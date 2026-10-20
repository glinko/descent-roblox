# Перенос разработки на другой компьютер

Приватный репозиторий: https://github.com/glinko/descent-roblox.
Основная ветка: `main`. Начальная точка в Studio — **`ProjectDescent.rbxlx` в корне**.
Файл содержит DataModel, сцену, установленные корабли, материалы и скрипты.
Код также сохранён отдельно в `src`. Git хранит историю предыдущих этапов.

## 1. Получить полную копию

На новом компьютере нужны Git, Git LFS и локально установленная Roblox Studio.
GitHub Desktop также включает Git LFS. Для приватного репозитория войдите в
GitHub под `glinko` либо под аккаунтом с предоставленным доступом. Например,
после установки GitHub CLI можно выполнить `gh auth login`.

В PowerShell, в каталоге для проектов:

```powershell
git lfs install
git clone https://github.com/glinko/descent-roblox.git
cd descent-roblox
git lfs pull
git lfs fsck
git status --short
```

Через GitHub CLI вместо `git clone` можно использовать
`gh repo clone glinko/descent-roblox`. Скачивание ZIP через браузер не заменяет
проверку LFS: архив может содержать текстовые указатели вместо моделей.
Файл Studio должен занимать около 58 МБ, а GLB — мегабайты, не 130 байт.
Правила LFS находятся в `.gitattributes` и распространяются на `.rbxlx`,
`.rbxl`, `.glb`, `.blend`, `.rgba` и `.zip`.

## 2. Открыть Studio

1. Войдите в Roblox Studio под аккаунтом владельца импортированных Roblox
   meshes, PBR-карт и аудио. Доступ к GitHub сам по себе не передаёт права на
   Roblox asset IDs; для другого Roblox аккаунта потребуется отдельно выдать
   необходимые права средствами Roblox.
2. Откройте корневой `ProjectDescent.rbxlx`, а не старый файл из `snapshots`.
3. Привяжите Script Sync к новому пути checkout. Старые абсолютные пути
   `C:/Users/admin/...` относятся к прежнему компьютеру.
4. При первой синхронизации сравните предложенные изменения. Не принимайте
   массовое удаление кода при ошибочном выборе папки.
5. Сохраните локальный Place, запустите один Play и проверьте ангар, выбор
   корабля, запуск полёта и Output. Остановите Play перед изменением сцены.

Привязки Script Sync:

| Studio | Каталог/файл checkout |
| --- | --- |
| `ReplicatedStorage/Shared` | `src/shared` |
| `ServerScriptService/Services` | `src/server/Services` |
| `ServerScriptService/Assets` | `src/server/Assets` |
| `ServerScriptService/ServerBootstrap` | `src/server/ServerBootstrap.server.luau` |
| `StarterPlayer/StarterPlayerScripts/Controllers` | `src/client/Controllers` |
| `StarterPlayer/StarterPlayerScripts/ClientBootstrap` | `src/client/ClientBootstrap.local.luau` |

Для папок Studio добавляет имя выбранного Instance: для Shared укажите родитель
`src`, для Services и Assets — `src/server`, для Controllers — `src/client`.
Два bootstrap скрипта привязываются отдельно. `.luau` означает ModuleScript,
`.server.luau` — Script, `.local.luau` — LocalScript.

Studio MCP подключается заново на новом компьютере через встроенные настройки
Assistant / MCP Servers и Quick Connect для установленного клиента. MCP
предпочтителен для DataModel и скриптов; локальное управление Windows остаётся
допустимым запасным способом. Учётные данные, SSH-ключи и настройки `.codex`
с прежнего компьютера в репозиторий не включены.

## 3. Проверить содержимое после клонирования

Нужен Python 3 из обычной установки. Сторонние Python-пакеты этим проверкам
не требуются. В Windows:

```powershell
py -3 -B tools/VerifySavedDesign.py
py -3 -B tools/VerifySharpSaved.py
```

На компьютере с командой `python` замените `py -3` на `python`.
Для checkpoint переноса ожидаются 408 совпадающих Luau-исходников,
845 поверхностей станции, 63 постоянных mesh IDs, 44 обломка, 14 collision
proxies и отдельные PBR-наборы. Эти скрипты читают XML и не запускают игру.
Контрольные суммы ключевых файлов записаны в
`TRANSFER_CHECKPOINT_20261020.json`; после дальнейшей разработки старые суммы
служат историческим checkpoint, а не требованием к новой версии игры.

Четырёх- и восьмиклиентные испытания ранее отложены владельцем. Перенос не
считает их выполненными и не запускает автоматически.

## 4. Какие модели передаются

Текущий состав игры описан в `FLEET.md`: Striker по умолчанию, новый Brood
Talon (19 500 треугольников), Tideborne Hunter, Venom Crest, Aether Sphere.
Меши и PBR-карты уже имеют постоянные Roblox asset IDs и сохранены в Place.
GLB текущего Brood Talon лежит в `assets/fleet/BroodTalon_LowPoly_Roblox.glb`.

В `assets/incoming/fleet-lowpoly-20261015` лежат **ещё не установленные в игру**
свежие кандидаты: Striker, Obsidian Warden, Aether Sphere, Tideborne Hunter и
Venom Crest. Их реальные счётчики, размеры и SHA256 находятся в `manifest.json`.
Исходные финальные GLB на прежнем компьютере не изменены.

Полные Blender-мастеры и большие производственные архивы остаются на сервере
192.168.88.122. Они не нужны для открытия сохранённого Place и продолжения Luau:

- `/home/user/ai/trellis2/exports/Descent_Sharp_Assets/`
- `/home/user/ai/trellis2/exports/Descent_Destruction_Blender/`
- `/home/user/ai/trellis2/exports/Brood_Talon_LowPoly_AI/`
- `/home/user/ai/trellis2/exports/Fleet_LowPoly_Review_20261015_BudgetFix/`

SSH-доступ к этому серверу на новом компьютере настраивается отдельно.
Сохранённый XML и новые кандидаты передаются через GitHub; проект Roblox
этой операцией не публикуется. Локальные новые снимки, временные файлы,
lock-файлы и секреты исключены `.gitignore`. Небольшие исторические снимки,
которые были закоммичены раньше, остаются в истории Git.

## 5. Ежедневная работа

Перед началом: `git pull --ff-only`, затем `git lfs pull`.
После изменений: остановить Play, сохранить Place, проверить `git diff`,
закоммитить нужный код и ассеты, затем `git push`.
Перед переключением компьютера убедиться, что коммит отправлен на GitHub.

Не редактируйте один Place одновременно на двух компьютерах: изменения
сцены требуют ручного согласования и плохо объединяются как обычный текст.
