export const CONFIG = {
  // Engine
  fixedStepHz: 60,
  fixedDelta: 1 / 60,
  maxFrameDelta: 0.1,
  maxPixelRatio: 2,
  debugParam: 'debug',

  // Player
  playerHeight: 1.75,
  playerRadius: 0.38,
  walkSpeed: 4.2,
  sprintSpeed: 7.0,
  movingThreshold: 0.1,
  playerMaxHealth: 100,
  playerInvulnSec: 1.2,
  staminaMax: 100,
  staminaDrainPerSec: 28,
  staminaRegenPerSec: 18,

  // GTA-style 3rd-person camera
  cameraDistance: 4.5,
  cameraMinDistance: 1.0,
  cameraHeight: 1.65,
  cameraSensitivity: 0.0022,
  cameraPitchMin: -0.55,
  cameraPitchMax: 1.0,
  cameraFollowLerp: 14,

  // Lifeless Model Enemies (unrigged)
  enemyHeight: 1.8,
  enemyRadius: 0.38,
  enemyActivationRadius: 20,
  enemyMoveSpeed: 3.1,
  enemyCatchRadius: 0.85,
  enemyDamage: 34,
  enemyTurnRate: 10,

  // Flashlight & Atmosphere
  fogColor: 0x05070a,
  fogDensity: 0.065,
  ambientColor: 0x1a2233,
  ambientIntensity: 0.35,
  flashlightColor: 0xfff5e4,
  flashlightIntensity: 7.5,
  flashlightAngle: 0.52,
  flashlightPenumbra: 0.45,
  flashlightDistance: 26,
  batteryMax: 100,
  batteryDrainPerSec: 1.6,

  // Progression
  totalKeys: 3,
  keyPickupRadius: 1.4,
  exitRadius: 2.0,
} as const;
