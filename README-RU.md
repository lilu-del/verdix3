# BlockCraft Launcher — Windows 11 x64 (v0.4 source)

Тёмный WinForms-лаунчер на .NET 8. Получает официальный Mojang version manifest, скачивает version metadata, client JAR, libraries/artifacts, Windows native classifiers и asset index/objects. Проверяет размер и SHA-1 там, где Mojang публикует эти значения. При запуске использует JVM/game arguments из современных metadata, legacy `minecraftArguments`, собирает classpath и извлекает DLL из Windows native archives.

## Как получить EXE без установки SDK на свой ПК
1. Создай репозиторий на GitHub.
2. Загрузи в него все файлы проекта, включая папку `.github`.
3. Открой **Actions** и разреши workflows, если GitHub попросит.
4. Запусти **Build Windows x64** или дождись автоматического запуска после push.
5. В завершённом запуске скачай artifact `BlockCraftLauncher-Windows-x64`. Внутри будет `BlockCraftLauncher.exe`.

## Ограничения этой сборки
- Вход только offline по нику. Это не Microsoft OAuth и не даёт доступа к серверам, требующим лицензионную online-auth.
- Java должна быть заранее установлена и совместима с выбранной версией Minecraft; автоустановки Java пока нет.
- Обработка rules/features пока базовая; не все редкие OS-specific варианты и классификаторы покрыты.
- Fabric, Forge и NeoForge ещё не реализованы.
- Не реализованы полноценные наследуемые профили/модифицированные версии и все дополнительные launcher features. Поэтому совместимость не гарантирована для каждой исторической версии и снапшота.

Не вводи пароль Microsoft в этот лаунчер: Microsoft-вход пока отсутствует. Игровые файлы скачиваются по URL, опубликованным в metadata Mojang.
