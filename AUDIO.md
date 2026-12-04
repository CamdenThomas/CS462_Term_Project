# Music

Music files are in `Assets/Project/DriveAssets/Music` (from the team Drive, see ASSETS.md). `MusicPlayer` (in `Scripts/Audio`) spawns itself on Play from `Audio/Resources/MusicPlayer.prefab`, so there's nothing to place in a scene.

- **Menu:** sneaky, playful theme
- **Gameplay:** one theme per stage: toy piano (Childhood), lo-fi guitar (Early Teen), night synth (Late Teen)
- **Report card:** calm piano. Call `MusicPlayer.PlayReportCard()`

Each stage has three loops that play in sync. Calm is silent in the house (`Calm In Gameplay` on the prefab is 0; raise it to bring it back): normal play is the house's own sounds, and music only means trouble. Tension fades in when a parent is near or suspicious, and Chase kicks in on the "!". The music is muffled while hiding. Stings play for "?", "!", caught and the demo win. `TaskComplete`, `StageComplete` and the two ending stings are in the folder, ready to hook up.

To replace a track, swap the clip on the prefab. A stage's Tension and Chase loops must be exactly half the length of its Calm loop.

# House sounds

With no music in normal play, the house carries the mood. These sounds are made in code (`ProceduralSound` in `Scripts/Data/Audio`), so there are no files to sync:

- **AmbientSound** (looping, from one spot): the fridge (runs a minute or two, shudders to a stop, rests), the kitchen clock, the laundry and bathroom tubes (buzz only while lit), the dying hall bulb (crackles as it stutters), the cartoon on in your brother's empty room (`SFX_TV_CartoonUpstairs`). They live under `House_Greybox/Sound/Ambience`. A recording dropped in an AmbientSound's `Recording` slot replaces the generated loop.
- **HouseSettling:** every 30 to 80 s the house groans from one of the spots under `Sound/Settling` (twice as often in the evening). About a third of the time it's a slow timber creak (`SFX_House_Creak`) instead of the deep groan (`SFX_House_Settle`). Both are in the walls, so walls never muffle them. Parents ignore it.
- **CreakyBoard:** stairs 3 and 14 and the landing board (`Sound/Creaks`) creak under you *and* under parents, so a creak on the stairs means someone is coming up. Crouching spreads your weight: crouched, you cross them silently, but standing up while you're on one makes it creak.
- **TVSet:** the living-room TV (`SFX_TV_CartoonLiving`) is on while a parent sits on a couch waypoint that points at it. Getting up switches it off with a click you can hear upstairs.
- **Distractions:** the mug smashing on the kitchen floor (`SFX_Cup_Shatter`, generated, three takes; parents hear it 8 m away), the router's boot beep once Dad has it working again (`SFX_Router_Beep`), and the tub tap running upstairs (a generated water loop on `Tub_Tap`, muffled through walls, that fades out when Mom turns it off).
- **ToyPiano:** your battery toy piano on the rug sometimes plays the start of its tune at night, slowing and going flat. It's the batteries. It never starts while you're right next to it.

- **Footsteps:** each person in the house has their own step, so you can tell who's coming without seeing them. Mom wears slippers (`SFX_Footstep_Mom`: a soft, quick scuff, heard to 12 m). Dad wears work boots (`SFX_Footstep_Dad`: a heavy heel-then-toe thud, heard to 22 m). You wear sneakers (`SFX_Footstep_Kid`: a light pat). All three are generated, five takes each (four for yours).
- **Dad dozing:** from 8:30 pm Dad dozes on the couch and snores (generated loop, `SFX` mixer group). He wakes to any noise raised on the `NoiseMade` channel near him: your footsteps (crouched steps are quiet enough to creep past), the creaky boards and the handheld game. Then he nods off again.
- **Brother's handheld game:** playing it loops tinny square-wave blips (`Blips`), which also raise `NoiseMade` (6 m radius).

An `SfxCue` with no recordings plays its `Stand In` sound instead (SFX_TV_Click, SFX_Fridge_Stop, the three footstep cues). Recordings added to its Clips list take over. Each play picks a random take, never the same one twice in a row. SFX_FloorCreak uses the five recorded takes in `DriveAssets/SFX/House`. SFX_House_Creak plays the same takes slowed to about 0.6 speed (a creak of timber far off), and SFX_House_Settle is the generated groan.

## Walls, doors and rooms

- **SoundOcclusion:** every 3D sound checks what's between it and your ears ten times a second. Each wall, floor or closed door cuts more of the highs and some of the level, so a cartoon behind a shut door is dull and comes through clear when the door opens. Whatever the sound sits inside (the fridge round its hum) doesn't count. It's added automatically to every SfxCue sound, AmbientSound, ToyPiano and parent voice.
- **RoomAcoustics** (`Sound/Acoustics`): 17 room boxes, each with a kind (bedroom, living room, kitchen, hall, tiled, closet). Everything you hear picks up the echo of the room you're standing in, easing as you walk between rooms. `Wetness` makes the whole house wetter or drier. Music and UI sounds stay dry. Select the object to see the boxes.
