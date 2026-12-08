BB Witch - Unity setup

Install / update
  Import BB_Witch_v10.unitypackage (imports cleanly over v4-v9), or unzip
  BB_Witch_v10_UnityAssets.zip into your Assets folder (gives Assets/BBWitch).
  Keep only ONE copy of the BBWitch folder in the project.

After updating to v10
  Run Tools > BB Witch > Build Playable Character again. It reimports every clip
  with the corrected root-motion settings (movement taken out of the pose, so the
  physics capsule alone moves her) and rebuilds the animator.

Playable character
  Menu: Tools > BB Witch > Build Playable Character
  - creates BB_Witch_Player.prefab with CharacterController, BB Player Controller,
    BB Health and all cloth/hair/chest physics
  - creates BB_Witch_Player.controller (locomotion, dash, block, attack slots,
    hit reactions, deaths)
  - adds BB Third Person Camera to the Main Camera (creates one if missing)
  - adds a ground plane if there is nothing under the character
  Press Play.

Controls                 Keyboard / mouse        Gamepad
  Move                   WASD / arrows           Left stick
  Run (hold)             Left Shift              LB
  Dash                   C (+ direction)         B (+ direction)
  Combo attack           Left click              X
  Heavy spell            Tap right click         Tap Y
  Charge spell           Hold right click,       Hold Y, release
                         release to fire
  Cast spell             Q                       RB
  Area spell             E                       RT
  Block (hold)           F                       LT
  Orbit camera           Mouse                   Right stick
  Zoom                   Scroll wheel            D-pad up/down
  Free / lock cursor     Esc / click             -

  Directions are camera-relative. Hold a direction while attacking or dashing
  to go that way; with no direction she attacks where she faces and dashes
  backward. All attacks are full body; she can keep moving at walk speed
  (Attack Move Speed) during attacks, combos and charging. Block locks her in
  place. Dashes make her invulnerable for 0.25 s.

  Works with the old Input Manager, the new Input System, or both.
  Legacy Input Manager only: gamepad Block, Area spell and camera stick are not
  available (Unity's default legacy axes have no triggers or right stick).

Damage from your own scripts
  GetComponent<BBWitch.BBHealth>().TakeDamage(amount, attackerPosition);
  - hits from the front while blocking are blocked (no damage)
  - picks the small/large reaction and death animation from the hit direction
  - events: onDamaged(currentHealth), onBlocked, onDied; Revive() restores her
  - test in Play mode: right-click the BB Health component > Test

Spell effects and scripting
  BB Player Controller events:
    AttackStarted(AttackInfo), AttackImpact(AttackInfo), Dashed(ActionDirection)
    AttackInfo has clip, kind, index, direction, charge (0-1).
  Actions you can call (e.g. from AI or your own input):
    Dash(ActionDirection), Attack(AttackKind, ActionDirection),
    BeginCharge(), ReleaseCharge(ActionDirection)
    ActionDirection.From(worldVector, transform) builds a direction;
    ActionDirection.None means "no direction". CurrentDirection is the
    player's input direction this frame.

Custom attack animations
  Select BB_Witch_Player > BB Player Controller > Custom Animations.
  - Combo / Heavy / Cast / Area: lists of up to 8 entries. Each entry has a
    clip, speed, impact (0-1, when AttackImpact fires) and recover (0-1, when
    she can act again). Leave a list empty to use the built-in clips.
    The combo chains through however many entries you add.
  - Charge Start / Charge Loop and Dash Forward / Back / Left / Right: assign a
    clip to replace the built-in one, leave empty to keep it.
  Clips should be Humanoid. Assignments are applied when you press Play.

Facing
  The player root holds the controller; the model is a child. On the first
  frame the model is turned automatically so her visible front matches the
  root's forward (setting: Model Facing = Auto / Forward / Backward).
  If you edited the controller to negate the turn direction, remove that edit.

Tuning
  BB Player Controller: speeds, gravity, turn speed, combo timing,
  dash distance/duration/cooldown, attack move speed, charge times.
  BB Third Person Camera: distance, sensitivity, pitch limits, shoulder offset,
  collision layers.
  BB Spring Bone System: Robe, Sleeves, Hair, Chest, Shoulder Cape physics.

Animation preview only
  Menu: Tools > BB Witch > Build Character Prefab  (cycle all 56 clips with Left/Right)
