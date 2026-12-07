---
name: design-system
description: Write or update a single mechanic specification in docs/GDD.md before implementation.
---

# Design System

Update `docs/GDD.md` for the target mechanic with these exact sections:
1. **Intent**: 1-2 lines on player feeling/goal.
2. **Rules**: Clear deterministic behavior.
3. **Inputs**: Keyboard/mouse actions involved.
4. **Edge Cases**: Boundary conditions (e.g., tab hidden, collision, zero stamina).
5. **Tuning Values**: Keys to add in `src/core/config.ts`.
6. **Acceptance Criteria**: Testable pass/fail bullets.
