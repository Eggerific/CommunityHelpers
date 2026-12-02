# Game Table (cards and deck)

How the cards are laid out on the Game scene table, and where to change it. The rules come from the team's design doc (*Community Helpers VR: Final Game Concept and Decisions*, Nov 3 2026).

## Rules this layout follows

| Decision | Pick | What it means on the table |
|---|---|---|
| D2 Turn structure | Face-up helpers (Van's version) | The helpers are laid out face up. All tool and workplace cards start face down in the draw deck. There's no starting hand: cards are drawn from the deck and laid on the hand mat. |
| D7 Helper slots | One slot per helper | Each helper has its own lane (its slot), with spots for **Tool**, **Workplace** and **AI**. The cards overlap a little so each one's name still shows. The helper card is the job card. |
| AI cards | Mixed into the main deck | There's no separate AI pile. The AI cards about the helpers in play get shuffled into the draw deck with the tool and workplace cards. |
| D1 AI cards | +1 for judging right either way | A **true** AI card goes on its helper's lane (it glides into the AI slot). A **false** one goes in the discard tray. Either one scores +1. |
| D5 Discard pile | AI cards only | The discard tray sits left of the hand mat. Only false AI cards stay there. Anything else dropped in it flies back to the hand with a hint. |
| D3 Who's playing | Solo | There's one hand, at the player's seat. |
| Quick play | First 3 helpers | Firefighter, Doctor, Librarian. Full game uses all 6. |

The **Community Helper** card art shows the job too ("Helps sick people"), so it works as the helper card and the job card in one. That's why each lane has no separate Job slot.

## Layout

```
                      [ You did it! ]  (pops up at the end)          Robo (back right)
   far     [***]   [***]   [***]   [***]   [***]   [***]      star track: 3 stars per helper (Tool, Workplace, AI)
           [ AI ]  [ AI ]  [ AI ]  [ AI ]  [ AI ]  [ AI ]
           [WORK]  [WORK]  [WORK]  [WORK]  [WORK]  [WORK]     each slot sits 4.5 cm farther
           [TOOL]  [TOOL]  [TOOL]  [TOOL]  [TOOL]  [TOOL]     than the one before it, 1.5 mm higher
           Fire    Doctor  Library Police  Teacher Mail       helper cards, face up

  (home)  DISCARD    [ hand mat: drawn cards go here ]       DRAW (tool + workplace + AI cards, face down)
                       [Play again]  [Home]   (rise out of the table at the end)
   near    ---------------------------- table edge ----------------------------
                                    (player)
```

- Everything the player touches is within about 40 cm of the table's near edge.
- Every empty slot shows a colored tag (teal Tool, purple Workplace, gray AI) in the strip its card will cover.
- Each lane has a drop zone (`LaneZone`) covering its whole column, from the hand mat to past the star track, edge to edge with its neighbors. A card whose middle lands in its own helper's zone glides into its own slot (the one whose `cardCategory` matches, e.g. `"Doctor/Tool"`). In another helper's zone, it's a wrong card. Dropping it right on its slot still snaps it in straight away.
- A card that snaps into a slot stops being a physics object (it goes kinematic), so the overlapping cards don't jitter or push each other. The slots step up only 1.5 mm each, so a card doesn't float when the slot under it is empty.
- Helper cards are locked in their slots. If a kid picks one up to look at it, it goes back to its slot when they let go.

## How it works

| Piece | File |
|---|---|
| Lanes, slots, mats, tags, piles; wires everything up | `Assets/_Project/Editor/CardTableBuilder.cs` |
| Card prefabs, the helper list and its order, card categories, the AI card list (`AiCatalog`) | `Assets/_Project/Editor/CardDesignsBuilder.cs` |
| AI card info (helper, true or false, hint line) and the discard tray | `Assets/_Project/Scripts/Game/AiSuggestion.cs`, `Assets/_Project/Scripts/Game/DiscardPile.cs` |
| Sets up at game start: picks 3 or 6 lanes, centers them, shuffles, stacks the deck (a starting hand can be turned on with Full/Quick Hand) | `Assets/_Project/Scripts/Game/CardTable.cs` |
| Slot snapping (Van's scripts) | `Assets/Scripts/CardPlaceSlot.cs`, `Assets/Scripts/CardScript.cs` |
| The rules: scoring, wrong cards, end of round | `Assets/_Project/Scripts/Game/CardGame.cs` |
| Per card: notices a wrong slot or the discard tray, flies back to the hand, floats back up when it's lost | `Assets/_Project/Scripts/Game/PlayCard.cs` |
| Progress on the table (star track), end sign, Home / Play again buttons | `Assets/_Project/Scripts/Menu/GameSceneController.cs`, built by `Assets/_Project/Editor/ProgressTrackBuilder.cs` |

To rebuild: **Community Helpers → Update Game Table (Cards, Progress, Robo)**. This replaces the `CardTable` group in `Game.unity` (and removes the old easel, if it's still there) and keeps everything else. In the editor the scene shows a fixed Full game deal. In Play mode, a new shuffle happens every game; set **Shuffle Seed** on `CardTable` to get the same deal every time.

With Unity closed, the same rebuild runs from the command line (it exits by itself when done):
`Unity.exe -batchmode -projectPath . -executeMethod CommunityHelpers.EditorTools.GameTableBuilder.UpdateGameSceneAndExit`

Van's earlier test slot, deck and card are switched off (not deleted) in the scene.

## How a round plays

Team decisions from Nov 16, 2026, on top of the design doc:

| | Rule |
|---|---|
| Drawing | Draw freely: there are no turns. The player picks up any card from the deck. Cards stay face down until the player turns them over (no auto-flip); a card goes into its slot face up either way. |
| Right card | Dropping a card anywhere on its own helper's lane (column) glides it into its spot and scores **+1**. The slot puffs sparkles, a "+1" floats up, the card pops and Robo gives a thumbs up. When a helper has all its cards, Robo nods. |
| Wrong card | If a card lands on another helper's lane, the card flies back to a free spot on the hand mat (D6), the same way up it landed. There's no penalty. |
| AI Suggestion cards | Each one says something about a helper ("A doctor uses a mail bag"). The player decides: **true** → put it on that helper's lane (it glides into the AI slot); **false** → put it in the discard tray. Right either way is +1 (D1). A false card in the tray flies onto the pile, which stacks up a little messily, and stays there (it can't be picked up again). The wrong call (a true card in the tray or on another helper's lane, or a false card on any lane) flies back to the hand, and that helper comes to the window with a hint. |
| Lost card | A card that falls off the table, or is thrown somewhere out of reach (the far end of the table, onto Robo), floats gently back up to a free spot on the hand mat. |
| Progress | All on the table, so nothing stands in front of the player. Past the far end of each lane is a dark strip with 3 star spots: **Tool**, **Workplace** and **AI**. The tool and workplace stars come as those cards go in. The AI star comes once that helper's true AI card is placed and every false AI card about them is in the discard pile (each of those still scores +1 on its own). A gold star spins out of where the card went and lands in that helper's next spot. The end sign counts the stars (18 in a full game, 9 in Quick play). When all of a helper's cards are in, its row of stars is full; nothing else pops up. A small **Home** button sits in the table's near-left corner. |
| End | When every card is placed: confetti from the title sign, sparkles on every slot, and Robo jumps. A "You did it!" sign with the star count pops up behind the lanes, the small Home button sinks away, and two big buttons rise out of the table over the hand mat: **Play again** (same mode) and **Home**. |
| Not used | No timer (D10, on hold), no "Explain why" (D4, dropped), and no controller vibration for now. |

A full game has 25 cards: 12 to place (6 helpers × Tool + Workplace) and 13 AI cards to judge (6 true, 7 false). Quick play has 12: 6 to place, 3 true AI cards and 3 false ones.

### AI Suggestion cards

The art is Van's (`Assets/CardS/AI_*`). `CardDesignsBuilder.AiCatalog` lists them; **Community Helpers → Cards → Rebuild Card Prefabs** (or Update Game Table) builds `Card_AI_<Helper>_True` and `Card_AI_<Helper>_False_<Key>`.

| Helper | True (AI slot) | False (discard) |
|---|---|---|
| Firefighter | A firefighter uses a fire hydrant | A firefighter works at school |
| Doctor | A doctor works at a hospital clinic | A doctor uses a mail bag |
| Librarian | A librarian helps you find books | A librarian puts out fires |
| Police officer | A police officer works at the police station | A police officer works at the post office; A police officer helps you find books |
| Teacher | A teacher teaches students using a whiteboard | (none yet) |
| Mail carrier | A mail carrier carries mail in a mail bag | A mail carrier works at a hospital; A mail carrier works at a library |

To add a card: put its FBX and PNGs in a folder under `Assets/CardS`, add a line to `AiCatalog`, add its hint lines to the HintBook (a rebuild adds a draft line for any card the book doesn't have yet), then run Update Game Table.

### Testing in the editor

In Play mode: **P** puts the next card where it goes (its slot, or the discard pile for a false AI card), **O** makes the wrong call with a card (it should fly back, and its helper comes to the window), **J** and **K** do the same as P and O but only with AI cards, **L** drops a card off the table (it should float back up), **H** shows a hint for a random card, **R** restarts and **Backspace** goes to the main menu. W isn't used because the Meta XR Simulator moves with WASD.

## Hooks for what's next

- **Hints** are built: the helper the card belongs to walks up to the window outside and talks in a speech bubble while Robo points at them. See [Hints.md](Hints.md). They start from `CardGame.WrongCard`, which fires with the card and the slot it was dropped on (null for the discard tray). `CardGame.Scored` fires on every right call.
- **Sounds** (in `Assets/Sounds`). All clips are set in `Assets/Resources/GameAudio.asset`: card pickup, Correct (`card_place_right`), Lane Done (`stack_clear`), Wrong (`card_place_wrong`) and Fanfare (`round_fanfare`, a placeholder in the same G-major chime style until a real one is made). `CardGame`'s own four Inspector slots override the asset when set. The classroom theme loops through the menu and the game without restarting.
## Not built yet

- Voice-overs for the hints and read-aloud (D8): a teammate is recording them. The hint bubbles show the text for now.
- A false AI card about the teacher (there's art for every other helper's).
- Timer (D10, on hold).
