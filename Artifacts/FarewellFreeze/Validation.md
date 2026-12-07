# Skull monk farewell control recovery

The original reported freeze was not reproduced with an available current player log. The local Player.log predates this report. The change addresses retained skill movement locks and coroutine failures that previously skipped gameplay restoration.

## Change

- Drive the farewell and its nested camera/banner enumerators through a guarded routine.
- Always release the cinematic's pause, input, physics movement and combat suspension when it finishes, fails or is interrupted.
- Do not restore the movement lock of a skill that was cancelled for the cinematic.
- Attempt pending defeat rewards after releasing controls when presentation fails. Existing reward idempotence prevents duplicates.

## Standalone validation

Windows x64, Mono, non-development build. Build succeeded with 0 errors and 1 warning. The executable ran in batch mode with a null graphics device; visual presentation was not evaluated by this test.

Three independent player processes exited with code 0. Each passed 10 checks, including real lethal skill damage, farewell/dialogue progression, resumed time, released movement/input locks, restored Rigidbody2D FreezeRotation constraints, re-enabled combat, and measured physical displacement after walking.

- `monk.txt`: actual monk energy wave final hit, farewell, physical walking.
- `sword.txt`: actual swordswoman drawing attack final hit, farewell, physical walking.
- `fault.txt`: destroy the vignette during a nested camera routine to force a presentation exception; recovery and physical walking still pass. The expected exception is retained in `fault-player.log`.

The fixture holds the boss stationary and disables its attack scheduling to ensure the charged skills hit consistently. The player's normal physics constraints are retained. PlayerClassRuntime is removed before activating the fixture player so SaveGameService never attaches to or writes its character save. Editor checks used an isolated save directory, and the previous override was restored.

`FarewellBuildValidation.cs.txt` preserves the fixture source. Temporary test scene/script assets were removed from Assets and the editor returned to ChooseCharactor. The executable in Builds/Farewell-QA is a focused regression fixture, not a distributable full-game build. Existing distributable executables require rebuilding to include the fix.
