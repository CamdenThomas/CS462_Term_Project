# House art

The house is meant to look like a dated, lived-in 90s family home that has gone a little wrong. Almost all of its surfaces are painted in code by editor scripts in `Assets/Project/Editor/ArtGen`. The rest are a few CC0 photo textures.

## Rebuilding

| Menu | What it does |
| --- | --- |
| **TroUble > Art > Rebuild House Textures** | Repaints every wallpaper, floor, fabric, rug, stain, decal, painting, poster, door face and book spine PNG (`HouseTextures.cs`, `PhotoGen.cs`, `WallDecals.cs`, `WoodGen.cs`, `BookGen.cs`). It also repaints the can and box labels, the shower curtain, bath water, plush towel, the torn poster and the houseplant leaf (`LabelGen.cs`). |
| **TroUble > Art > Dress House** | Applies them to the scene (`HouseDressing.cs`). It rebuilds the shell meshes with UVs in meters and the right wallpaper per room. It sets the materials, puts the panel faces on the doors and walnut on the trim, and fills the two bookcases. It also recreates `House_Greybox/Dressing`: carpets, curtains, hall art, stains, the railing cap, the closet marks, sun fading, outlets, the roof shadow cap and the wood floor band over the front door. Then it runs the props pass (`HouseDressing.Props.cs`, shapes in `HouseDressing.Shapes.cs`), which models the things that were still greybox. |
| **TroUble > Art > Audit House** | Lists corner notches, doors that swing into something, and coplanar faces that could flicker (`HouseAudit.cs`). It changes nothing. |
| **TroUble > Art > Fix Corner Notches** | Fills the square gap left where two walls (or baseboards) meet at an L without overlapping. |
| **TroUble > Art > Rebuild Bedding** | Rebuilds the mattresses, duvets and pillows. |
| **TroUble > Art > Rebuild Drawings** | Repaints the five crayon drawings your desk leaves on the wall (`DrawingGen.cs`). |
| **TroUble > Art > Rebuild Ending Pictures** | Repaints the pictures on the gallery's ending cards in `DriveAssets/UI/Endings` (`EndingArt.cs`): Up In Smoke (the house at night with its roof on fire), Lights Out (the whole street dark and the transformer sparking), Grounded. Literally. (your window boarded up in an X, crutches against the siding) and Lemon Fresh (the bleach jug in front of a hospital heart monitor: one beat, then flat). The main menu's `GalleryPanel` points at them; slots 5 and 6 are locked `???` placeholders. |
| **TroUble > Art > Story Props** | Repaints the height marks by your closet door and the brother's door signs, and rebuilds the things the week's story changes (`HouseDressing.Story.cs`, also part of Dress House). Each has a `StoryFlagProp` that flips it behind a card when a story flag is set: the KEEP OUT / NO SNITCHES sign on the brother's door, and `Picture_Hall_3` swapped for a nail and a brighter square of wallpaper after you ask Dad about the pictures. |

Dress House is safe to run again. It replaces `Dressing`, the bookcase `Contents` and every `Model_*` child, and updates meshes in place, so prefabs and references keep working. Anything you place by hand under `Dressing`, a bookcase's or cabinet's `Contents`, or a `Model_*` object is lost when it runs, so put your own props elsewhere.

### Props

The props pass leaves the original greybox objects where they are, because their colliders, interactables and scripts still do the work. It does one of two things to each:

- It turns off the greybox renderer and adds a `Model_<name>` child with the modeled version. This is used for the tub, taps, vanity, toilets, sinks, range, hood, counter top, trash can, toaster, microwave, washer and dryer, couch, armchair, computer, office chair, CRT, console and every window (casing, two sashes with glass, a sash lock). These models are in `HouseDressing.Fixtures.cs`.
- It gives the object's own mesh a new shape. This is used for the stove knobs and burners (the knob still turns when the gas is on), dirty plates, cookie boxes, the trash bag, pots, soil, clothes piles, the beanbag, shirts, coats, shoes, chair legs and backs, and the appliance bodies.

Meshes are saved in `Art/Meshes/House/Props.asset`.

What it adds:

- **Kitchen cabinets:** these are full, and on purpose everything is in the wrong cabinet. Glasses sit where the plates go and cans are under the sink. Pans are in an upper cabinet. The flatware is dumped loose in the bottom of the west cabinets beside an empty organizer.
- **Brother's room:** the space poster is torn in half on purpose. The left half is still taped to the west wall, away from the window, with a scrap left under the top-right tape. The other half is balled up on the floor.
- **Door clearance:** any kitchen cabinet door that would swing into a wall or the stove's knobs is set to open less (90 rather than 95).
- **Plants:** the leaves and stems are remodeled in the two plant prefabs themselves (`Prefabs/Level/Prop_Plant_Bush` and `Prop_Plant_Palm`): curved, folded blades with the `Leaf.png` texture. Any plant whose leaves reach into a wall or a set of blinds is slid out, and its fronds are narrowed if the gap is too small. The living-room palm goes on the far side of the TV, by the window.
- **Cabinet contents:** anything that would poke through a cabinet's sides or door is slid back inside it, and the west counter is pulled out of the pantry wall.

The range's knobs are also the gas-leak distraction. `Furn_Stove/StoveControls` has `StoveDistraction.cs`, which leads to the first ending, "Up In Smoke" (`Data/Endings/Ending_GasLeak.asset`, shown by `EndingScreen.cs`). Mom always gets there in time on her own. The house only goes up if something else keeps her busy long enough while the gas is on. The tub upstairs does that (she spends 20 s cleaning up); the cup in the kitchen (6 s) doesn't. Don't move or remove `Knob_1` or `Burner_1`: the distraction turns them.

After moving walls, doors or furniture, run Audit House. It should report 0 corner notches and 0 door swings. The coplanar list will never be empty: hidden contact faces and the window mullions against the sky panes are expected.

## Where things live

- PNG/JPG textures: `DriveAssets/Textures/House`, `Drawings` and `CC0`. They're synced through Drive like every other image (see ASSETS.md), so run `./push` after rebuilding them.
- Materials: `Art/Materials/House` (`MH_*`), plus the existing `M_*` materials, which now have textures.
- Generated meshes: `Art/Meshes/House` (`HouseShell.asset`, `BoxUV.asset`, `Dressing.asset`) and `Art/Meshes/Bedding`.

## Room styles

Wallpaper is set per room in the `Rooms` table at the top of `HouseDressing.cs`. Wallpapers have no strip seams, except in the laundry and the half bath.

| Room | Look |
| --- | --- |
| Living room, foyer, stairs, landing and hall | Wood paneling, sage floral above. Over the open stairwell the floral carries on up to the roof (`WP_LivingUpper`). |
| Kitchen | Gingham with apples. No backsplash; the paper runs down to the counter. |
| Dining room | Beadboard, wine stripes |
| Parents' room | Blue pinstripe, rosebuds |
| Your room | Stars and moons, balloon border |
| Your closet | The previous owners' paper: faded harvest gold and avocado |
| Brother's room | Navy and red tartan, sports-pennant border |
| Bathroom and half bath | Pink tile. The upstairs bathroom's paper above the tile has no seams (`WP_BathUp`). |
| Study | Hunter green with a gold trellis, a mallard and cattail border at the chair rail (`WP_Study`) |
| Laundry | Plain paint |

Woods:

- Kitchen and bathroom cabinets are honey oak, with cathedral-arch doors (flat panels on the short ones).
- Room doors, the front door, door casings and baseboards are dark walnut. The room doors are six-panel.
- The stairwell railing wall carries the floral paper, with a painted sage cap rather than wood.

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
- On the bedroom wall just left of your closet door, faded pencil height marks for TOM and BEA, kids from before your family moved in, never painted over. Nobody ever added yours. Beside them, darker and newer, are the marks of a girl named ELLIE who never lived here. The names are constants at the top of `WallDecals.cs`.
- A torn patch high in your closet shows an older pink rose paper underneath.

## Credits

`DriveAssets/Textures/CC0` holds WoodFloor051, Carpet016, Plaster003, Wood049 (oak) and Wood067 (walnut) from [ambientCG](https://ambientcg.com), CC0 (public domain). See `CREDITS.txt` in that folder.
