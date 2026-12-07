# Story: Childhood, Week 1

The school week now has a story. It's told on the cards you already see every day (wake-up, school, dinner, and the end-of-day recap), and some beats ask you a question in the dialogue box. Your answers set **story flags** that later beats check, and they move the hidden life traits.

## Where it lives

| File | What it is |
| --- | --- |
| `Assets/Project/Data/Story/Childhood_Week1_Story.asset` | The beats themselves. Edit them in the Inspector. |
| `Assets/Project/Scripts/Data/Definitions/StoryWeek.cs` | `StoryWeek` / `StoryBeat` / `StoryChoice` / `StoryOption` |
| `Assets/Project/Scripts/Data/Enums/StoryMoment.cs`, `StoryCheck.cs` | Which card a beat goes on, and the "how did the day go" checks |
| `Assets/Project/Scripts/Core/DayDirector.cs` | Picks the beats for each card and runs their questions (see `// ---- Story ----`) |

The DayDirector in `House.unity` has a new **Story** header (`story`, `showDialogue`, `dialogueChosen`). It's already wired. Clear `story` to turn the story off.

## How a beat works

- **Day** (0 = Monday) and **Moment** (Morning, School, Dinner, Recap) say when it shows up. Each beat shows at most once.
- **Only if:** a `StoryCheck` (caught yesterday, missed homework, and so on), trait thresholds (`NeedsTraits`), `RequiresFlags` (needs all of them), and `BlockedByFlags` (skipped if any one is set).
- **When shown:** it can set a flag and change traits.
- **Question:** if `Choice.Options` isn't empty, the dialogue box opens once the card is closed. Each option can set up to two flags, change traits, add Suspicion, and show a reply. Recap beats can't ask questions, because the next morning is already on its way.
- Dinner beats only play if you sit down for dinner. Skipping dinner means missing that part of the story, which is on purpose.

## The week

The week has two threads: **your brother's secret** and **the pictures that face the wall**. Both build on things already in the house: the two hall pictures turned around, and the closet height marks (K, D, and the unexplained ELLIE).

| Day | Beats |
| --- | --- |
| **Mon** | A new chore chart is on the fridge. The science fair is announced for Friday. The phone rings at dinner and nobody answers it. Through the wall you hear a name: "Ray." |
| **Tue** | Mom marks your height in the closet (a hint that you'll outgrow the vents), next to the ELLIE marks. **Dinner choice (Brother):** cover for him tomorrow? *Got it* (+Bond) / *What do I get?* (+Communication) / *I'm telling Mom* (−2 Bond, +Trust). |
| **Wed** | You notice the turned pictures. **Dinner choice (Mom):** "Where is your brother?" *Library* (lie: +2 Bond, +Comm, −Trust, +Suspicion) / *He went out* (−2 Bond, +Trust) / *Ask Dad* (dodge). Each answer has its own recap, and so does skipping dinner. |
| **Thu** | The morning shows the payoff for whatever you did about your brother (a candy bar, an "INTEREST" note, or a KEEP OUT / NO SNITCHES sign). At school, Creativity ≥ 2 (you drew this week) gives you a science fair idea. **Dinner choice (Dad):** ask who's in the pictures (learn about Uncle Ray, −Trust) / ask if he ever got in trouble (+Trust) / ask to be excused (+Discipline). |
| **Fri** | Science fair: a ribbon if you had the idea, the participation ribbon if not. Your parents show up only if Family Trust ≥ 6, and your brother sneaks in if Brother Bond ≥ 2. If you asked about Ray, at dinner Dad tells you he left the night he turned 18 and never came back: "Look out for each other." Recap: *"That was one week. You're eight. Ten more years of this."* |

Uncle Ray, who left at 18, is meant as a seed for the later stages and the kicked-out ending. ELLIE is left unexplained on purpose for now.
