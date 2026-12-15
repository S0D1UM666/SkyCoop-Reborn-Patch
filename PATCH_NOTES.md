# SkyCoop Reborn — fixes for The Long Dark 2.61

Unofficial patch on top of [SkyCoop](https://github.com/Filigrani/SkyCoop) (branch `Reborn`, Beta 1, built for TLD 2.59), MIT.
The patch is code-only — no game assets are included.

## Fixes

1. **Packet handler isolation** — `Server.ExecutePacketEvent` and the client packet dispatcher are wrapped in try/catch with logging; `NetworkReceiveEvent` checks `AvailableBytes` before `GetInt()` and recycles the reader in `finally`. A malformed or short packet no longer takes down the host or the client.
2. **Unknown player slot** — packets from a peer whose id has no player entry are logged and dropped instead of throwing NRE in `GetPlayer(Client.Id)` handlers.
3. **Container payloads > 64 KB** — container data is sent with `PutLargeString` / `GetLargeString` instead of `Put(string)` (which writes a `ushort` length and throws `OverflowException` past 65534 bytes).
4. **Atomic saves** — `ServerData` and scene files are written through a temp file + replace (`FilesManager.WriteFileAtomic`), so a crash mid-write can't leave a half-written save.
5. **Scene load hang** — removed the forgotten `while (true) { }` debug loop in `ScenesDataManager.LoadScene`.
6. **Container validation** — `AddContainer` rejects empty GUIDs, GUIDs longer than 128 chars and payloads over 512 KB.
7. **Transform traffic** — player position/rotation/tilt are sent at most 20 times per second (`PlayersManager.c_TransformSendInterval`) instead of every frame change.
8. **Interpolation** — `Comps.cs` had the far/near branches inverted: near movement snapped and large jumps lerped. Now teleports snap and normal movement is lerped.
9. **Deferred packets** — `Client.ProcessAllDelayedPackages` returns readers to the LiteNetLib pool.
10. **Clothing sync** — `ClothingData.GetCopy` now copies `m_Body2Damage`; `ClothingData.Equals` compares condition (2% threshold) so wear is re-sent to other players; a red `[Clothing] no mesh in the player bundle for GEAR_...` log line is written once for items the bundle has no mesh for.
11. **Server save deletion** — the multiplayer save list shows the server *name*, but the folder on disk is named after the *seed*. Delete used the name, found no folder and silently did nothing. It now resolves the entry by index and deletes the seed folder, with a log line on success, on a missing folder, and on failure.
12. **Mod settings page** — the SkyCoop settings button hid the main options tab before touching the mod settings page. When the page was missing (old `ModSettings` build), the menu was left blank with no way back. The page is now looked up first; if it is missing, the action is logged and nothing is hidden.
13. **HUD banner** — the mod no longer overwrites `Panel_HUD.m_ExperimentalBuildLabel` with its name and version.
14. **Game data folder** — installers that ship data in `Mods/SkyModData` were ignored: the mod wiped and used an empty `Mods/_rebornTemp`, so the New Game mode list was empty and weather data was missing. `FilesManager.InitFolders` now uses `SkyModData` when it exists and never deletes it.
15. **Stale connection after returning to menu** — leaving a game without the mod's disconnect flow kept the client marked as connected, so Join showed `GAMEPLAY_AlreadyConnected`. The client is now cleaned up when the main menu scene becomes active, and `GetDeterministicSeed` handles an empty scene name.
16. **Container contents vanishing after search** — the `ContainerDescriptorHook` reported a searched container as Empty before its pending items were instantiated, and again right after the close handler called `DestroyAllGear`. It now waits for the panel to close and for pending gear to be empty; the close handler records the final state itself.
17. **Safehouse customization** — re-enabled the native TLD customization mode in multiplayer (`SafehouseManager` patches removed) and added `SafehouseSync`: when customization stops, the client snapshots scene placements (`PlaceableManager.SerializeScenePlacements`), decoration links (`DecorationItem.SerializeAll`) and repaired/ broken decorations (`BrokenDecorationInteraction.SerializeAll`), compresses and sends them. The server stores the snapshot per scene, includes it in scene saves, broadcasts it to other players in the same scene and sends it to players loading that scene.

## Build

Requires .NET SDK 6 and the dependencies used by the original project (`REDcat.Modding.TLD.Il2CppAssemblies 2.60.0`, `ModSettings`, `LiteNetLib 2.1.4`, etc. — see the original README).

```
dotnet build SkyCoopClient/SkyCoopClient.csproj -c Release
dotnet build SkyCoopServer/SkyCoopServer.csproj -c Release
```

## Notes

- The container packet format changed, so **all players must use the same build**.
- Tested by static review and in a single-player host session (hosting, autosaves, wildlife sync). Two-client network sync was not tested.
- The release archive also contains a rebuilt `ModSettings.dll` (upstream `zeobviouslyfakeacc/ModSettings` v1.9.0 source, MIT). The stock 1.9.0 binary crashes on TLD 2.61 while building the settings page; the rebuild fixes the renamed rebinding button lookup, `UIGrid.GetChildList` signature change and the removed `m_MainMenuItemTabs` field, and makes the page lookups null-safe.
