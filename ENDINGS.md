# Endings

| # | Ending | How to get it | What plays |
| --- | --- | --- | --- |
| 1 | **Up In Smoke** (`gas_leak`) | Turn the stove on and keep Mom busy elsewhere (the tub works). | Explosion |
| 2 | **Lights Out** (`hairdryer`) | Turn on the upstairs tub. The hairdryer on the end of the tub rim becomes usable while the water runs: *Knock the hairdryer into the tub*. | Sparks, strobing lights, then the power dies |
| 3 | **Grounded. Literally.** (`window_fall`) | In your bedroom, hold Use on the window: *Climb out the window*. | The view tips over and drops, then a thud |
| 4 | **Lemon Fresh** (`bleach`) | The white bottle on top of the dryer in the laundry room. | The room sways, turns green and fades out |

All three new props sit under a new root object, **EndingProps**, in `House.unity`. HouseDressing doesn't touch that object, so it's safe to re-run. Move or restyle the props freely.

The bleach jug, the hairdryer and its cord are built in code by the **PropMesh** component (`Scripts/Environment/PropMeshes.cs` has the shapes), so they show up in the editor without any model files. The jug's label is a PNG saved as `Art/Props/T_BleachLabel.bytes`, so it stays in Git. Their materials are the `M_Prop_*` files in `Art/Materials`. To edit the cord's path, change **Cord Points** on the hairdryer's *Model > Cord* object. To use a real model instead, replace the *Model* child (keep it named and parented the same way so *Hide On Use* still finds it).

## Adding another ending

1. Create an Ending asset (**Create > TroUble > Data > Ending**) and give it a unique Id, Title, Description and Hint.
2. Put an **EndingTrap** component on any object with a collider. Set its Prompt, Hold Time and Ending, and set Ending Reached to the `EndingReached` channel. Use *Only While Going* to make it depend on a distraction (the hairdryer uses the tub), and *Hide On Use* for things that should vanish when it triggers.
3. Add the ending to **EndingScreen > Gallery Order** in `House.unity`, then fill in its name and hint in the **Gallery Panel** in `MainMenu.unity` (6 slots, 4 used).
4. Optional: add its Id to one of EndingScreen's effect lists (`explosive`, `electric`, `falls`, `woozy`). Without one it does a plain fade to black.

The gallery cards for endings 2–4 still use the placeholder picture.
