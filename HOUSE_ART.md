# House art

The house is meant to look like a dated, lived-in 90s family home that has gone a little wrong. Almost all of its surfaces are painted in code by editor scripts in `Assets/Project/Editor/ArtGen`. The rest are a few CC0 photo textures.

## Rebuilding

| Menu | What it does |
| --- | --- |
| **TroUble > Art > Rebuild House Textures** | Repaints every wallpaper, floor, fabric, rug, stain, photo, painting and poster PNG (`HouseTextures.cs`, `PhotoGen.cs`). |
| **TroUble > Art > Dress House** | Applies them to the scene. It rebuilds the shell meshes with UVs in meters and the right wallpaper per room. It sets the materials, retextures furniture, and recreates `House_Greybox/Dressing`: carpets, curtains, hall photos and stains (`HouseDressing.cs`). |
| **TroUble > Art > Rebuild Bedding** | Rebuilds the mattresses, duvets and pillows. |
| **TroUble > Art > Rebuild Drawings** | Repaints the five crayon drawings your desk leaves on the wall (`DrawingGen.cs`). |

Dress House is safe to run again. It replaces `Dressing` and updates meshes in place, so prefabs and references keep working. Anything you place by hand under `Dressing` is lost when it runs, so put your own props elsewhere.

## Where things live

- PNG/JPG textures: `DriveAssets/Textures/House`, `Drawings` and `CC0`. They're synced through Drive like every other image (see ASSETS.md), so run `./push` after rebuilding them.
- Materials: `Art/Materials/House` (`MH_*`), plus the existing `M_*` materials, which now have textures.
- Generated meshes: `Art/Meshes/House` (`HouseShell.asset`, `BoxUV.asset`, `Dressing.asset`) and `Art/Meshes/Bedding`.

## Room styles

Wallpaper is set per room in the `Rooms` table at the top of `HouseDressing.cs`:

| Room | Look |
| --- | --- |
| Living room | Wood paneling, sage floral above |
| Kitchen | Gingham with apples |
| Dining room | Beadboard, wine stripes |
| Foyer, landing and hall | Mustard damask |
| Parents' room | Blue pinstripe, rosebuds |
| Your room | Stars and moons, balloon border |
| Bathroom and half bath | Pink tile |
| Brother's room, study, laundry | Plain paint in different tints (dusty blue for your brother) |

## The eerie part

These details are deliberate, so don't "fix" them:

- Water stains on the ceilings, including one over your bed.
- Drip streaks down two walls.
- Pale rectangles where frames used to hang (`Ghost_Frame`).
- The photo of the house has a figure in an upstairs window.
- The family portrait over the TV has a tall shape standing behind the family.

## Credits

`DriveAssets/Textures/CC0` holds WoodFloor051, Carpet016 and Plaster003 from [ambientCG](https://ambientcg.com), CC0 (public domain). See `CREDITS.txt` in that folder.
