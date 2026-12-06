# Combat: what's left to clean up

Things that are weak because they were copied from the web version rather than designed
for Unity, or that cost more than they should. Strike items off as they're done.

## The field (BattleScene)

- Done: enemies stand at fixed spots on the map and the view follows the party, so the map
  and the enemies move together; sizes are set once per fight, not every frame of a walk.
- Enemies are spread evenly from the first fight to the map's end. A location may want its
  own spots (or a gap the party walks before the first fight); that's data to add.
- The sizes and heights still come from the web's 2.5D projection (camHeight, horizon,
  focal, depths): ten numbers producing a few positions and sizes. Place figures in pixels.
- Editing a figure in the prefab does nothing: BattleScene overwrites its position, size,
  corners, label and rings when a fight starts.
- The Combo counter's place is computed from the projection, not an object you place.
- Defeated enemies stay as invisible objects for the rest of the location.

## Data still typed into code

- Colors: the accent, panel and line colors are retyped across BattleView, HpBar, Board,
  BattleFx and the build scripts. One shared palette.
- End turn's normal look (#ffffff0f fill, white border) is hard-coded in BattleView instead
  of read from the prefab.
- The zoomed card's tag order (owner, own tags, keywords, categories, damage / support) is
  fixed in BattleView.
- Enemies all use the same placeholder standee; enemies.json has no look for each yet.
- cards.json "sfx" (sounds) is a web leftover: nothing reads it. Decide where sounds live
  (probably beside fx, per attack, plus a default per keyword).

## Visual effects

- CastEffect (playing a card: an effect or a character animation, by the card's "cast" or
  its owner) and HitEffect (a hit's projectile by the attack's "fx" or its keyword, plus the
  Every Hit effects such as DamageNumbers) are the slots. No casts exist yet.
- Done: the web's hit effects, one per hit, under the battle's Effects layer: ArrowShot
  (arrow), Bolt (lightning) and SkyStrike (thunder, Thunderbolt's), drawn with BoltLine and
  Art/Fx; they pool their pieces with Unity's ObjectPool. The thunder's flash covers the
  field only, under the top bar and the dock.
- The Replay word still lives in BattleFx; it could be an effect too.
- Cards will need to name their effects and animations (cast, fx, sounds) once real ones exist.

## Performance

- Each hand card's live numbers need a simulated play on a copy of the fight. They're
  cached until the fight changes (Combat.Version), but every change still copies the fight
  once per card. One copy per change could serve the whole hand.
- The damage preview copies the fight again on every hover change.
- Combat.Clone copies every list with LINQ; each card play allocates a formula reader, and
  each action allocates its event list.
- CardOf / SlotOf in BattleView are LINQ searches, called many times per redraw.
- The zoomed card's side panel is built from new objects on every zoom.
- The HP bar rebuilds its label string every frame while it animates.
- The eight SVG backdrops are still imported (at 2160 × 1215) though nothing uses them now.

## Shop

- In the shop's upgrade and remove picker, cards can't be zoomed (a click there picks the card).
- Done: a wave can fix the shop's offers after it, roll by roll (shopOffers in Data/locations.json);
  the tutorial's shop uses it. Other offers are still random.
- The relic bar (owned relics on screen during a fight) isn't there yet.

## Maps

- Done: battle pins only hold their location and place; tier, waves, boss and state come
  from the data and Progress, and a cleared fight marks its pin.
- The world map's country pins still list their locations and tiers by hand (their details
  rows). Their cleared counts, "Not yet open", open or locked colors and the world title's
  count are drawn from the progress (WorldMap.Draw).
- The region maps are crops of the web version's world drawing, rendered to PNG with headless
  Edge (the crop is the inner viewBox); the Training Grounds crop is plain grassland, with no
  art of its own yet.
- Progress isn't saved; it starts from the list set on it in the scene.

## Story

- The dialogue's characters are placeholders (a pale shape with the name); real art goes in
  DialogueView's portraits by character id.
- The main menu shows on every launch and Start game always plays the prologue and
  introduction1 to introduction3 (no save yet).
- The opening conversations' English and Japanese lines (and the girls' and the player's
  shown names in introduction1) are the Chinese with [en] / [jp] in front, until translated
  (prologue_reading and the prologue's captions are translated); line 11 stands in for the races, not yet decided.
- The settings button (TopCanvas) stays on top during conversations; the gem counter is
  hidden during them (DialogueView's hideDuringDialogue) and on the main menu
  (MainMenu's hideWhileShowing).
- The tutorial's steps (point at the Training Grounds, then the Drill Yard) are written in
  Tutorial.cs with their targets set in the scene; once there are more steps they should
  be data, like the conversations.

- The first fight's speech bubble (drill_yard1) is played by Tutorial's firstFightTalk a
  second after the Drill Yard fight starts; the fight-event triggers come next.

- The second tutorial fight (Sparring Ring) has its opening conversation (introduction4) but
  no walkthrough yet, and tutorial2 is a first-draft deck. The closing conversation (demo_end)
  mentions buttons at the bottom right to go back to the start or quit, which don't exist yet.

## Smaller things
- Outside Play mode the battle's standees show old placeholder positions and sizes; a fight
  places and sizes them from the projection when it starts (BattleScene only keeps the
  backdrop's shape in Edit mode). The elf's size is set by hand to match the mage's
  (elfPlace's height), so moving the mage means updating the elf too.

- The project blends see-through layers in linear light, so a dim or panel at a web alpha
  looks much lighter than on the web (0.6 darkens about a third). The dialogue converts its
  dim and the menu's is set to match; the battle's, shop's and gallery's dims and the
  see-through panels still use the web's alphas.

- "1 cards": the card count text (gallery.count, also the pile viewer) has no singular.
- The pile viewer is the card gallery prefab, made inside the battle the first time; its
  canvas is set to sort over the battle in code.
- Scenes recorded the battle's layout-driven sizes as overrides when it was placed, which
  kept prefab moves from reaching them (cleared once; watch for it coming back).

- Buttons and hand cards get their fade components (CanvasGroup) added at runtime instead
  of having them in the prefab.
- The zoomed card's side panel is built in code, so it can't be styled in the prefab.
- Opening a battle changes the EventSystem's drag threshold for the whole game.
- The battle switches the top bar's tokens pill on and off itself; the top bar should.
- The BattleTest scene is a copy of Game with the maps removed; changes to Game's top bar
  don't reach it.
- Playing changes the dynamic font atlases (Assets/Fonts/*.asset show as modified).
- Fast mode, sounds, the settings' give-up button, the shop and the relic bar aren't in
  the Unity battle yet.
