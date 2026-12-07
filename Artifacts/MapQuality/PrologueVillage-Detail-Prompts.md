# PrologueVillage detail pass

Built-in ImageGen edited the foreground and village as separate layers. The final sprites retain the original 3764×2118 canvas and exact alpha channel. They combine the original image with locally aligned detail from each generated edit.

## Shared prompt

Use case: precise-object-edit. Make a high-fidelity detail restoration of the attached Unity 2D game sprite layer, using it as the exact edit target. Match the source framing and 16:9 canvas, horizon and relative dimensions exactly. Keep the Korean fantasy illustration, its colors, lighting, and silhouettes. Concentrate on tiny legible material detail in roof tiles, weathered wood grain, stacked stone and leaves. Preserve exact position of every roof, lantern, flag, railing, riverbank, arch, and vegetation mass, pixel-aligned at normalized canvas coordinates. Keep transparent spaces transparent. No additions, no camera change, no glow or broad relighting, no extra sharpening halos, no text. Highest native landscape resolution possible. This is a registered replacement texture with runtime effects mapped to source image positions.

- Foreground sprite, preserve tree canopies, gate opening, flags, the lantern pair, water lilies, grass top, and the depth of the stone ground.
- Midground village layer, preserve the bridge and river, all lantern pairs, the waterwheel, roofs, cloth canopies and all visible water contours.

## Section repaint

Built-in ImageGen generated four tightly framed edits. The final textures combine the registered repaint with the previous layer and its alpha. The existing shader regions keep the previous image through feathered margins.

Use case: precise-object-edit. Complete a professional high-detail hand-painted game environment repaint of the exact input crop. Treat this as a localized edit of a layered Unity sprite in Korean fantasy style. Create convincing small-scale signed paint strokes and material textures so the difference reads clearly at 1080p game scale. Target natural realistic material definition as in an exquisitely detailed RPG background. Preserve exact camera, boundaries, relative positions, object proportions, symbols, lantern positions, canopy geometry, ground line, soft daylight palette and atmosphere. Match the input aspect ratio and crop precisely and leave negative space transparent. Do not add or move objects or alter the sky cutout. No lettering or outline sharpening effects. Highest native pixel resolution.

- West entry. Repaint individual ceramic tiles, chipped gray stone blocks, scuffed grain on the posts, hanging fabric weave and tiny garden foliage.
- East gate. Repaint individual ceramic roof tiles, timber grain and joinery, the stacked stone foundations, straw, pottery and background foliage.
- Village bridge. Repaint individual roof ridges, cherry petals, wood latticework, bridge boards and carved stone masonry.
- Watermill district. Repaint roof tile grooves, weathered beams, wheel spokes, terrace stone and fine leaves.


## Shader-animated detail pass

Built-in ImageGen edited the moving lanterns, fabric, platform props, and tree. Local texture registration retains the previously painted map's canvas and exact alpha. Props use a 2× atlas with unchanged normalized UV coordinates. The separately imported cherry tree also uses a 2× version of its original sprite bounds.

Use case: precise-object-edit. Precisely retouch this crop of a side-scrolling Korean fantasy village texture for a shipped video game. High-fidelity localized repaint with clean fine material definition visible on screen. Match object registration, exact red and blue division of every lantern, attachment pivots, original silhouettes, crop and aspect ratio. Keep the wood post and cloth contours in their original positions and lighting. Work inside original objects. Preserve transparent regions. No additions, no background replacement, no perspective change, no letters or new patterns, no extra bloom and no sharpening halos.

- Two large hanging red-over-blue paper lanterns on one post. Give the original paper crisp fine folds and subtle fibers, well defined dark metal top and bottom bands, and a clear illuminated center with a few small divisions in paper. Refine worn wood and twine. Keep attachments, lights, and rims registered to the reference.
- Two cloth banners and the orange and cream canopy. Render crisp woven fibers, construction seams, restrained tiny crease highlights, sharper tassels, and the same exact existing flower emblems. Preserve each scallop, attachment, and stripe, with natural daylight.
- Refine the four hanging blue-bottom red-top lanterns, including paper ribs and slim dark rims, the poles and tiny Korean roof over the right pair. Increase nearby wood lattice and masonry detail where visible as supporting context. Preserve the four hanging lights and their varied sizes and positions.

- Use case: precise-object-edit. Retouch this exact Korean fantasy side-scrolling game trim atlas, preserving the exact 1060:620 atlas layout and the object positions, framing, proportions, cutout and negative-space areas. Do not rearrange. In the top left, refine the floating wooden platform plank grain, rope fibers, and three hanging canvas pennants. At top right refine the wooden banner frames and fabric seams and original emblems. At bottom right refine the stone lantern and cherry branch. Keep lighting, palette, and camera. Fine weathered fibers, natural worn timber and subtle stone texture. No new elements or text.
- Use case: precise-object-edit. Retouch this exact game sprite of a blossoming Korean fantasy cherry tree as a production texture. Keep exact image framing and aspect ratio, crown silhouette, root and trunk position, every major branch fork, original pink color and painted daylight. Resolve individual petals and buds with fine natural detail in place of smeared clusters, and refine bark grain without outline halos. Preserve the transparent background. No extras.


### Applied assets

- Assets/_Project/Art/Layer1_foreground_3764x2118_MotionDetail.png
- Assets/_Project/Art/Layer2_village_3764x2118_MotionDetail.png
- Assets/_Project/Art/Environment/PrologueVillage_AnimatedPropsHD.png
- Assets/_Project/Art/Environment/PrologueVillage_SakuraHD.png

## East banners and west tree

Built-in ImageGen edited three tight crops. The final pixels are registered to the foreground sprite and confined to the requested areas. The texture retains the previous alpha, dimensions and sprite geometry.

- Use case: precise-object-edit. Retouch the attached game layer crop. Keep pixel-registered framing, the exact full silhouette of the large tree, all boughs, trunk, original hanging flags and rooftop. Increase material definition only in the tree. Render deep bark fissures, thin bark ridges, a few subtle moss flecks and distinct leaf groups with clear veins, keeping original warm sunlight and dark green masses. Keep flags and rooftop unchanged, and keep the negative space fully transparent. No new objects, no palette change, no broad contrast enhancement. Use the same aspect ratio and highest native detail.
- Use case: precise-object-edit. Retouch the attached game layer crop. Increase clarity only on the central cream banner and its edging, tassels and fastening stitches. Keep the exact dark red circular flower crest, its shape, size and placement. Give the banner fine naturally lit woven linen that reads at reduced game scale, sharper major seam stitching, and a clean readable crest. Match exact crop, pose, fabric folds, proportions, silhouette, color and fastenings. Keep surroundings intact, no additions or new pattern.
- Use case: precise-object-edit. Retouch the attached game layer crop. Increase clarity only on the big red banner, fabric edging and its fastening stitches. Keep the original round white flower crest exactly, same size, shape and placement. Give the banner fine naturally lit red woven fabric that reads at reduced game scale, clear seam stitches and clean crest edges. Match exact crop, fabric folds, proportions, light and silhouette. Keep lamp, pole, green surroundings and stone ornament intact, no additions or new patterns.

- Applied asset: Assets/_Project/Art/Layer1_foreground_3764x2118_FinalDetail.png


## Upper-right tree and remaining village detail

Built-in ImageGen supplied one registered tree crop and three village crops. The foreground edit is confined to the upper-right tree. The village changes favor the remaining soft architecture, foliage and masonry, with feathered protection around effect regions. Both textures keep their original dimensions and alpha.

Use case: precise-object-edit. Local detailed texture restoration of this exact cropped layer from a painted Korean fantasy side-scrolling game. Absolutely preserve normalized positions and shapes of all landmarks, camera framing, aspect ratio and transparency, as well as the original painted lighting and depth. Render visible fine material detail at playable scale, with natural painting, without halos. Do not add objects, move geometry, or add lettering. Refine only the areas requested below. Highest native resolution.

- Refine only the large tree behind the tiled roof, with clear individual leaves, layered leaf clusters, bark fissures and weathered boughs. Preserve its exact silhouette and shade. Keep all roof tiles and the entire roof framing intact.
- Resolve the dense leafy crown, ceramic tile ridges, wooden lattice and chipped terrace masonry in this west village crop. Preserve every lantern, cream canopy and major plant clump.
- Refine the soft middle-distance houses with legible roof tiles and window lattice, the treetops, blossoming tree clusters and the stone bridge railing and masonry. Preserve exact lanterns, river reflections, waterfall and ground silhouettes.
- Refine the soft watermill building, waterwheel boards, right-hand background roof and lattice, deep-green leaf clusters, and riverbank stone. Preserve the exact silhouettes of the lantern pair, the waterfall and banks, the canopy and the existing transparency.

- Assets/_Project/Art/Layer1_foreground_3764x2118_CanopyDetail.png
- Assets/_Project/Art/Layer2_village_3764x2118_RefinedDetail.png

