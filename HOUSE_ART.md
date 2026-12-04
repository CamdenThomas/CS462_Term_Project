# House art

The house is meant to look like a dated, lived-in 90s family home that has gone a little wrong. Almost all of its surfaces are painted in code by editor scripts in `Assets/Project/Editor/ArtGen`. The rest are a few CC0 photo textures.

## Rebuilding

| Menu | What it does |
| --- | --- |
| **TroUble > Art > Rebuild House Textures** | Repaints every wallpaper, floor, fabric, rug, stain, decal, painting, poster, door face and book spine PNG (`HouseTextures.cs`, `PhotoGen.cs`, `WallDecals.cs`, `WoodGen.cs`, `BookGen.cs`). |
| **TroUble > Art > Dress House** | Applies them to the scene (`HouseDressing.cs`). It rebuilds the shell meshes with UVs in meters and the right wallpaper per room. It sets the materials, puts the panel faces on the doors and walnut on the trim, and fills the two bookcases. It also recreates `House_Greybox/Dressing`: carpets, curtains, hall art, stains, the railing cap, the closet marks, sun fading, outlets and the roof shadow cap. |
| **TroUble > Art > Audit House** | Lists corner notches, doors that swing into something, and coplanar faces that could flicker (`HouseAudit.cs`). It changes nothing. |
| **TroUble > Art > Fix Corner Notches** | Fills the square gap left where two walls (or baseboards) meet at an L without overlapping. |
| **TroUble > Art > Rebuild Bedding** | Rebuilds the mattresses, duvets and pillows. |
| **TroUble > Art > Rebuild Drawings** | Repaints the five crayon drawings your desk leaves on the wall (`DrawingGen.cs`). |

Dress House is safe to run again. It replaces `Dressing` and the bookcase `Contents`, and updates meshes in place, so prefabs and references keep working. Anything you place by hand under `Dressing` or a bookcase's `Contents` is lost when it runs, so put your own props elsewhere.

After moving walls, doors or furniture, run Audit House. It should report 0 corner notches and 0 door swings. The coplanar list will never be empty: hidden contact faces and the window mullions against the sky panes are expected.

## Where things live

- PNG/JPG textures: `DriveAssets/Textures/House`, `Drawings` and `CC0`. They're synced through Drive like every other image (see ASSETS.md), so run `./push` after rebuilding them.
- Materials: `Art/Materials/House` (`MH_*`), plus the existing `M_*` materials, which now have textures.
- Generated meshes: `Art/Meshes/House` (`HouseShell.asset`, `BoxUV.asset`, `Dressing.asset`) and `Art/Meshes/Bedding`.

## Room styles

Wallpaper is set per room in the `Rooms` table at the top of `HouseDressing.cs`. Wallpapers have no strip seams, except in the laundry and the two bathrooms.

| Room | Look |
| --- | --- |
| Living room, foyer, stairs, landing and hall | Wood paneling, sage floral above. Over the open stairwell the floral carries on up to the roof (`WP_LivingUpper`). |
| Kitchen | Gingham with apples. No backsplash; the paper runs down to the counter. |
| Dining room | Beadboard, wine stripes |
| Parents' room | Blue pinstripe, rosebuds |
| Your room | Stars and moons, balloon border |
| Your closet | The previous owners' paper: faded harvest gold and avocado |
| Brother's room | Navy and red tartan, sports-pennant border |
| Bathroom and half bath | Pink tile |
| Study, laundry | Plain paint |

Woods:

- Kitchen and bathroom cabinets are honey oak, with cathedral-arch doors (flat panels on the short ones).
- Room doors, the front door, door casings, baseboards and the stair railing cap are dark walnut. The room doors are six-panel.

Cabinet and room doors hinge on their face, like real doors. Room doors open 90 degrees, cabinet doors 95.

## The eerie part

These details are deliberate, so don't "fix" them:

- Water stains on the ceilings, including one over your bed.
- Drip streaks down two walls.
- Pale rectangles where frames used to hang (`Ghost_Frame`), darker paper where furniture used to stand, and sun-bleached paper round the windows.
- Two hall pictures are turned to face the wall.
- There are no family photos. The art is thrift-store pictures, each with one thing wrong:
  - **Field** (living room): a pale figure at the tree line.
  - **Geese**: one bird flies the other way.
  - **Ship**: a rowboat with a standing figure and no oars.
  - **Dog**: it looks sideways.
  - **House at night**: one lit upstairs window with someone in it.
  - **Chair**: the chair's shadow has a person sitting in it.
- The mantel clock on the living room bookcase is stopped at 3:17. A china figure on the study bookcase faces the wall.
- Inside your closet, pencil height marks for you and your brother. Beside them, darker and newer, are the marks of a girl named ELLIE who never lived here. The names are constants at the top of `WallDecals.cs`.
- A torn patch high in your closet shows an older pink rose paper underneath.

## Credits

`DriveAssets/Textures/CC0` holds WoodFloor051, Carpet016, Plaster003, Wood049 (oak) and Wood067 (walnut) from [ambientCG](https://ambientcg.com), CC0 (public domain). See `CREDITS.txt` in that folder.
