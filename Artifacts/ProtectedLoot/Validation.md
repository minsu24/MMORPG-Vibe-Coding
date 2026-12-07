# Important dropped loot recovery

Protection applies to custom loot from non-respawning PersistentBossController encounters and to all FirstAcquisitionOnly items (including BoarHorn and GiantHeart). Ordinary loot and repeatable dungeon loot remain unchanged unless the item is explicitly first-acquisition-only. The toad quest relic already uses saved quest state and retains its investigation interaction.

An earned entitlement is registered with a unique ID when a protected pickup is initialized. The save file stores pending entitlements separately from inventory. Manual pickup consumes the entitlement before publishing inventory callbacks. Leaving a map/menu or quitting releases pending loot for collection; loading also releases saved pending loot. Full inventories retain the entitlement and retry while playing after space becomes available. Protected physical pickups do not expire on their ordinary lifetime, and unique drop suppression includes pending entries whose physical pickup no longer exists.

Validated in Unity play mode using isolated files under Artifacts/ProtectedLoot/Saves. The normal save directory was not changed. 32 checks passed in Validation.txt:

- 22 functional/save-file checks: actual WorldItemPickup collection, ordinary drop exclusion, serialized quantity/IDs, physical pickup destruction, repeat loads, idempotent automatic collection, full inventory retention, freeing a slot, unique-drop suppression, reentrant inventory callbacks, and legacy saves with no pending field.
- 9 integration checks using an actual character, SaveGameService.SaveNow, PortalSceneTransition to MainScreen and back to MovementPrototype, and the real RestoreCharacter pipeline.
- 1 quit check: leave a BoarHorn pickup uncollected, write its pending record, stop play (OnApplicationQuit), and verify the actual file contains exactly one inventory reward and no remaining entitlement.

The final runtime console had no errors. The editor was returned to ChooseCharactor, play mode stopped, and the previous save-directory override and play-mode start scene restored. No standalone build was generated for this change; existing executables need rebuilding.

Compatibility: existing saves load without requiring a version change. Items already lost before this change have no saved pending entitlement; their prior quantities/acquisition cannot be reconstructed safely and are not invented by migration. An abrupt process termination can recover the last successfully saved state, not unsaved progress.
