# Prototype controls and next steps

## PC controls
- WASD: move
- Mouse: rotate/look
- Space: jump
- Left mouse or J: melee attack

## Android follow-up
The player controller exposes `RequestMobileAttack()`. Add a Canvas with a Button and connect its OnClick event to this method. Add a virtual joystick or Unity Input System on-screen stick for movement/look. The current prototype reads Unity's legacy Horizontal/Vertical and mouse axes; enable **Active Input Handling: Both** in Player Settings if your project uses the new Input System.

## Recommended next milestones
1. Replace primitive player/monster meshes with rigged models and animation controllers.
2. Add a sword model, hit reaction, attack animation, and hit timing.
3. Add touch joystick, camera drag region, jump and attack buttons.
4. Add inventory, crafting, resource gathering, and grid/freeform building.
5. Stream larger world regions and save kingdom/player state.
6. Add first-person camera mode and settings toggle.
