# SkyCoop Reborn — патч для The Long Dark 2.61

Неофициальные исправления поверх [SkyCoop](https://github.com/Filigrani/SkyCoop) (ветка `Reborn`, Beta 1, собран под TLD 2.59), лицензия MIT.
Только код — игровые ассеты (модели, текстуры, бандлы) сюда не входят.

## Что исправлено

1. **Падение хоста и клиента от битого пакета** — обработчики пакетов (`Server.ExecutePacketEvent`, клиентский диспетчер) обёрнуты в try/catch с логом; `NetworkReceiveEvent` проверяет `AvailableBytes` перед `GetInt()` и возвращает reader в пул в `finally`.
2. **Пакеты от неизвестного слота игрока** — отбрасываются с записью в лог вместо NRE в `GetPlayer(Client.Id)`.
3. **Контейнеры больше 64 КБ** — данные контейнера отправляются через `PutLargeString` / `GetLargeString` (обычный `Put(string)` пишет длину в `ushort` и бросает `OverflowException` на 65534 байтах).
4. **Атомарные сейвы** — `ServerData` и сцены пишутся через временный файл и замену (`FilesManager.WriteFileAtomic`), краш посреди записи не оставляет битый сейв.
5. **Зависание при загрузке сцены** — убран забытый отладочный `while (true) { }` в `ScenesDataManager.LoadScene`.
6. **Валидация контейнеров** — `AddContainer` отбрасывает пустой GUID, GUID длиннее 128 символов и данные больше 512 КБ.
7. **Трафик позиций** — позиция/поворот/наклон отправляются не чаще 20 раз в секунду (`PlayersManager.c_TransformSendInterval`) вместо каждого кадра.
8. **Интерполяция** — в `Comps.cs` ветки «далеко/близко» были перепутаны (близкое движение ставилось скачком, далёкое сглаживалось). Теперь телепорты — мгновенно, обычное движение — плавно.
9. **Отложенные пакеты** — `Client.ProcessAllDelayedPackages` возвращает reader'ы в пул LiteNetLib.
10. **Синхронизация одежды** — `ClothingData.GetCopy` копирует `m_Body2Damage`; `ClothingData.Equals` сравнивает износ (порог 2%), чтобы повреждения уходили другим игрокам; для вещей без меша в бандле один раз пишется красная строка `[Clothing] no mesh in the player bundle for GEAR_...`.

## Установка (готовые DLL)

В разделе **Releases** лежит архив с `SkyCoopClient.dll` и `SkyCoopServer.dll` — заменить оба файла в `TheLongDark\Mods\`, старые сохранить как `*.dll.orig`.
**Всем игрокам нужен один и тот же билд** — формат пакетов контейнеров изменён.

## Сборка из исходников

Нужен .NET SDK 6 и зависимости оригинального проекта (`REDcat.Modding.TLD.Il2CppAssemblies 2.60.0`, `ModSettings`, `LiteNetLib 2.1.4` и т.д. — см. README вышестоящего проекта).

```
dotnet build SkyCoopClient/SkyCoopClient.csproj -c Release
dotnet build SkyCoopServer/SkyCoopServer.csproj -c Release
```

`fixes-upstream.patch` — тот же набор изменений в виде patch-файла к апстримной ветке `Reborn` (commit 4433925).

## Что не проверялось

- Сетевая синхронизация на двух и более клиентах (нужна живая сессия).
- Тесты проводились по коду и в одиночном хост-сеансе (хостинг, автосейвы, спавн зверей).

Оригинал и вся заслуга за мод — [Filigrani и участники SkyCoop](https://github.com/Filigrani/SkyCoop). Лицензия MIT, см. `LICENSE`.
