# MovementPrototype background detail study

Generated with the built-in image generator, using the existing tutorial map as the visual/layout reference. MovementPrototype now uses the four generated panels. The original background sprite and transform are retained, with its SpriteRenderer disabled. A copy of the scene before integration is preserved as MovementPrototype-BeforeHD.unity.

The first whole-map repaint was returned at 2048×768 rather than the requested 3840×1440. A subsequent half-map study returned at 1448×1086. Those outputs were not presented as native 4K assets. To increase actual pixel density, the final study uses four individually generated portrait panels, each verified from its PNG header as 1024×1536. The combined canvas coverage is 4096×1536, twice the original dimensions and four times the pixel count.

## Final native-resolution panels

1. [Left tree, shrine and stone guardians](../../Assets/_Project/Art/Tutorial%20Map/tutorialMapImage/MovementPrototype_BackgroundHD_01.png)
2. [Temple mountain and fence](../../Assets/_Project/Art/Tutorial%20Map/tutorialMapImage/MovementPrototype_BackgroundHD_02.png)
3. [Moonlit valley and meadow](../../Assets/_Project/Art/Tutorial%20Map/tutorialMapImage/MovementPrototype_BackgroundHD_03.png)
4. [Lantern post, cart and thatched hut](../../Assets/_Project/Art/Tutorial%20Map/tutorialMapImage/MovementPrototype_BackgroundHD_04.png)

The panels have been imported as uncompressed sprites, with no mipmaps, no non-power-of-two resizing, Max Size 2048 and 200 pixels per unit. The four panels cover approximately the original sprite's local width and height at its existing transform scale. No upscaling was applied to the generated outputs.

Integration is saved in Assets/_Project/Scenes/TutorialMap/MovementPrototype.unity. Four sprites are grouped under Square/HD Background, with a SortingGroup retaining the original sorting layer and order. Adjacent tiles overlap by 0.45 local units and use the existing lit Temple Background Patch shader for a short horizontal feather. The outer background bounds remain identical to the original, and all 11 Collider2D components and transforms compare unchanged. FHD 1920x1080 camera captures were inspected in edit and play mode (Applied-Play-Left.png and Applied-Play-Right.png); generated artwork still has some variation between neighboring panels. The runtime console had no errors. A standalone executable was not rebuilt. Test saves used an isolated directory, and previous editor test settings were restored.

## Prompts and reference studies

- [Final four-panel prompts](QuarterPanelPrompts.txt)
- [Whole-map prompt](Prompt.txt)
- [Half-map prompt](LeftPanelPrompt.txt)
- [Whole-map composition preview](FullComposition-Preview.png)

Final prompt constraints: retain the moonlit Korean fantasy environment, existing landmark order, flat ground at approximately 84% of image height, crisp foreground bark/leaves/stone/reeds, distant-only atmospheric haze, and no characters, interface, readable text or new traversal geometry. Output one 2:3 portrait quarter per panel at native 1024×1536.

## Ground continuity repair

A new built-in generated transparent ground strip is saved at Assets/_Project/Art/Tutorial Map/tutorialMapImage/MovementPrototype_GroundContinuous.png (2172x724). Prompt: GroundStripPrompt.txt. It is applied under Square/HD Background/Continuous Ground. Four instances alternate horizontal mirroring so neighboring texture-edge samples match exactly. A fixed top sprite border preserves grass detail while the stone body extends to the original map bottom. All four visual ground bands share the same elevation. The original four-panel grass/stone transitions are covered. FHD captures Ground-Continuous-Aligned.png and Ground-Continuous-Right.png were inspected. GroundRepairValidation.txt confirms all Collider2D components and transforms remain unchanged, and neighboring ground bounds meet within floating point tolerance. The scene is saved; the executable was not rebuilt.
