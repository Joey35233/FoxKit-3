# TPP VFX property investigation

Of the original 78 IDs, **38 names were recovered and 40 remain unresolved**. The remaining IDs occupy 41 slots across 14 node classes. They account for 2,357 property occurrences in 661 of the 1,188 sampled files.

| Evidence for the remaining IDs | Count |
|---|---:|
| More than one observed value | 13 |
| One observed value | 20 |
| No sample | 7 |
| Full 48-bit ID in TPP | 22 |
| Additional full IDs from Ground Zeroes | 12 |
| Only the 32-bit table ID found | 6 |

The first three rows describe sample coverage. The last three describe hash evidence. The remaining IDs comprise 21 floats, 13 booleans, 5 unsigned integers and one string.

## Which unknown properties affect behavior?

**18 of 40 distinct unknown IDs have a confirmed downstream use of their values.** Two more affect curve validation through array lengths alone. These counts come from static analysis of the TPP executable identified below. They establish reachable uses in code, not how often players encounter the effects. A graph can contain disconnected nodes or select a different branch.

| Strongest evidence | Distinct IDs | Node classes and zero-based slots |
|---|---:|---|
| Value affects behavior after setup | 18 | SoundCall 6, 7 · BulletLine 20, 23, 27–29, 63, 67, 68 · TrailShape 19 · CameraFollow 2 · EffectTimeScale 1 · OrientationAnime 4 · Sprite2D 14 · Droplet 2 · GraphEmit 1, 3 |
| Only array length affects validation | 2 | GraphEmit 0, 2 |
| Value read during setup, no downstream consumer found | 2 | CollisionCheckVector 0 · TimeCurveVector 0 |
| Table entry with no identified property read | 18 | ReceiveVector 0 · BulletLine 9, 21, 24 · TrailShape 11 · RibbonShape 3 · FireMaterial 1–6, 13–18 · GraphEmit 4 |

BulletLine 24 and TrailShape 11 share ID `0x612D357A`, so the last row covers 19 slots. The 20 TPP value reads include all 18 downstream uses and the two setup-only observations. A value copied, scaled or hashed into the property block counts as a setup read. For downstream use, the code must consume the result in a later decision, calculation or output. No identified read is weaker evidence than a demonstrated no-op. Preserve every slot for binary round trips.

Of the 18 confirmed IDs, 16 appear in the sample set. The other two are the GraphEmit control values. The [coverage table](#full-ids-with-value-reads) counts stored occurrences, including setup-only reads.

For the hash recovery method and executable examples, see [partial hash inversion](hash_inversion.md).

## Recovered during this investigation

`FxSpriteRotShapeNode` slot 11 is **`rotationByParticleDirection`**. Its name hashes to `0x6675E5014C1B`, matching the instruction at `0x1419A2A18` and the table ID `0xE5014C1B`. In `UpdateSpriteRotShape` at `0x1419A47A0`, the flag selects a branch that projects motion onto the camera axes and computes rotation with `atan2`. The flag was on 163 times and off 1,758 times across 821 files.

The [property search](crack.py) recovered the following additional names. The two occurrences of `luminousTemperature` share one ID. The four `FxOldVersionMaterialNode` properties are passed to `CalculateLightSourceColorFromTemperature` at `0x1419C1040` in slot order 4, 2, 1, 3.

| Node | Slot | Name | Matched ID | EXE address |
|---|---:|---|---|---|
| `FxCameraCorrectionVectorNode` | 3 | `rotateDirectionAxisEnablePriorityCut` | `0x5D9D22D34390` | `0x1419E09A5` |
| `FxCameraCorrectionVectorNode` | 4 | `rotateDirectionAxisScaleLookUp` | `0x1AD1B4A484CB` | `0x1419E0982` |
| `FxCameraCorrectionVectorNode` | 5 | `rotateDirectionAxisScaleSideTurned` | `0x804556C2B781` | `0x1419E095F` |
| `FxCameraCorrectionVectorNode` | 6 | `rotateDirectionMoveScaleSideMax` | `0x0E8C8C3C9820` | `0x1419E0919` |
| `FxCameraCorrectionVectorNode` | 7 | `rotateDirectionMoveScaleZMax` | `0xAC4778176DC8` | `0x1419E093C` |
| `FxSoundCallProgramEffectNode` | 4 | `enableRangeDelayMode` | `0x27354EF4B1E6` | `0x1419C326A` |
| `FxBulletLineProgramEffectNode` | 22 | `enableTailShrinkAnimation` | `0x4A227CA4AE7B` | `0x140499A33` |
| `FxBulletLineProgramEffectNode` | 37 | `maskTextureScrollDragCurve` | `0xE5ACF62A` | — |
| `FxBulletLineProgramEffectNode` | 51 | `smokeScatterDirectionDragCurve` | `0x2F136739DFC3` | `0x1404999B6` |
| `FxBulletLineProgramEffectNode` | 52 | `smokeScatterDirectionOffsetRate` | `0xBF8D283A241E` | `0x140499991` |
| `FxBulletLineProgramEffectNode` | 53 | `smokeScatterSinCurveFrequency` | `0x692DAD7105FB` | `0x140499CD8` |
| `FxBulletLineProgramEffectNode` | 54 | `smokeScatterSinCurveStartRandom` | `0xC9F2328263C6` | `0x140499CFD` |
| `FxBulletLineProgramEffectNode` | 55 | `smokeScatterSinCurveWidth` | `0x7A86C5BFC21D` | `0x140499CB3` |
| `FxBulletLineProgramEffectNode` | 56 | `smokeScatterSpeedRandomRange` | `0xAA56D704532B` | `0x140499C6B` |
| `FxCloneShapeNode` | 3 | `enableAlbedoColorMask` | `0x3159B0A863CB` | `0x1419C45FF` |
| `TppLensFlareProgramEffectNode` | 6 | `luminousTemperature` | `0x49F72642E962` | `0x14075260A` |
| `FxRibbonShapeNode` | 14 | `uScrollSpeedScale` | `0x92C758A8BE3C` | `0x1419DD9FA` |
| `FxRibbonShapeNode` | 18 | `vScrollSpeedScale` | `0x8A766C6C9E19` | `0x1419DDA1D` |
| `FxSpotLightShapeNode` | 6 | `enableIrradiantionPoint` | `0xF63EB0704C46` | `0x1419D331A` |
| `FxSpotLightShapeNode` | 10 | `irradiantionOffset` | `0x1F776293603F` | `0x1419D3348` |
| `FxCenterScrollVectorNode` | 0 | `enableRotationShiftPool` | `0x10DAAA90B6B2` | `0x1419E219D` |
| `FxWindEmitNode` | 1 | `rangeWindEmitScale` | `0x5718EEC73B0B` | `0x1404980B6` |
| `FxLightVectorNode` | 0 | `dotCameraAxisZ` | `0xC7EB4E931E9A` | `0x141995994` |
| `FxSoundCallShapeNode` | 8 | `soundDefaultEventName` | `0x1BFC2C691B64` | `0x1419D249D` |
| `FxDistanceNumEmitNode` | 1 | `numOneDistanceBuffer` | `0x2F0E996A1E16` | `0x1419BBF20` |
| `FxOldVersionMaterialNode` | 1 | `luminousColor` | `0xF42682839428` | `0x1419C115F` |
| `FxOldVersionMaterialNode` | 2 | `luminousColorDeflection` | `0x9E401F14DF64` | `0x1419C1138` |
| `FxOldVersionMaterialNode` | 3 | `luminousLumen` | `0x3D01F88C633C` | `0x1419C1190` |
| `FxOldVersionMaterialNode` | 4 | `luminousTemperature` | `0x49F72642E962` | `0x1419C1111` |
| `WindFxWindFlowVectorNode` | 2 | `ignoreTurbulence` | `0x548D13226820` | `0x140498BC6` |
| `FxSpreadVectorNode` | 5 | `outerIsUniformInterval` | `0x363AD8F07EBD` | `0x1419EB8E5` |
| `FxConstantMaterialNode` | 18 | `scrollTurbulanceSpeed` | `0xA59CFBFFDA19` | `0x1419BED02` |
| `TppLensFlareProgramEffectNode` | 11 | `useLimitDistanceOfShapes` | `0x164A32CA14EC` | `0x1407525DF` |
| `FxScrollAnimationMaterialNode` | 17 | `scrollTurbulanceSpeed` | `0xA59CFBFFDA19` | `0x1419C28A1` |
| `TppLensFlareShapeNode` | 11 | `useLimitDistanceOfShapes` | `0x164A32CA14EC` | `0x140759345` |
| `TppWeatherScrollAnimationMaterialNode` | 11 | `scrollTurbulanceSpeed` | `0xA59CFBFFDA19` | `0x140758884` |
| `FxBulletLineProgramEffectNode` | 30 | `lineOrbitType` | `0x9444ECCE68E7` | `0x140499D2A` |
| `FxBulletLineProgramEffectNode` | 58 | `smokeScreenShaftDelayFrame` | `0xD4A8781AAC2C` | `0x1404999DB` |
| `FxBulletLineProgramEffectNode` | 59 | `smokeScreenShaftRandomRange` | `0x48E5AE8F8BA3` | `0x14049996C` |
| `FxTrailShapeNode` | 0 | `alphaExpandingScale` | `0xA2B96A15D311` | `0x1419D9A41` |
| `FxSoundCallProgramEffectNode` | 5 | `enableReferenceParticleHeadPosition` | `0xDA4810CA0B28` | GZ `0x140E7364E` |

The 32-bit match for `maskTextureScrollDragCurve` falls between `maskTextureFile` and `maskTextureScrollSpeed` in the EXE. Slot 51 independently confirms the same `DragCurve` suffix on this node. No 48-bit load was found for slot 37, so a collision remains possible.

### Runtime evidence

- `enableReferenceParticleHeadPosition` matches TPP table ID `0x10CA0B28` and the GZ load at `0x140E7364E`. GZ setup sets bit 21 at `0x140E73670`. The program effect dispatcher at `0x140E65340` passes the emitter list to `0x140EAC7D0`. The bit test at `0x140EAC8AF` selects a temporary transform for the callback. When the first emitter is available, the dispatcher transforms its first position into world space, uses that translation with identity axes, then restores the original transform. The flag was off in all 285 TPP samples. No TPP setup read was identified.

- `FxTrailShapeNode.alphaExpandingScale` is stored at offset `0x44`. Both trail builders at `0x1419D7090` and `0x1419D8280` subtract one from it and interpolate the multiplier toward one along the strip. The samples contained 43 ones and eight zeros.
- `FxBulletLineProgramEffectNode.lineOrbitType` was 1 in 12 instances and 0 in eight. The paired `smokeScreenShaftDelayFrame` and `smokeScreenShaftRandomRange` fields were nonzero in six and four instances respectively.
- `outerIsUniformInterval` selects the evenly spaced branch of `ExtendVectorInit` at `0x1419EACB0` when `outerRangeOnly` is on. It starts at zero, advances by `rangeAngle` divided by the particle count and samples one force for the batch. The branch with the flag off samples a random angle per particle. The flag was set in 283 of 1,616 instances, including 40 with `outerRangeOnly` off.
- `scrollTurbulanceSpeed` has the same ID in three material tables. The EXE spelling uses an a in `Turbulance`. At `0x1419BEE00` and `0x1419C2B40`, it scales two randomized phase increments each frame. Their sines modulate the two rotation channels. Across the three classes, 316 of 336 values were 3.14 or approximately π.
- `useLimitDistanceOfShapes` reaches `LensFlareFilter::Update` at `0x1407821D0` through `UpdateFilterParam` at `0x140716A90`. In `LensFlareShape::BuildPrimitivePacket` at `0x14070D120`, distance scaling modes 2 and 3 use the individual shape's `limitDistance` at offset `0x2C4` when the flag is set. Mode 2 affects intensity and mode 3 affects size. Eight program nodes used the flag. All 13 shape nodes had it off.
- `FxSpotLightShapeNode` stores slot 6 in bit 4 and packs slot 10 as a half float. At `0x1419D3470`, the flag gates a call to `SetIrradiationPoint`. The offset moves the point along the rotated local Z axis. Both property IDs require the spelling **irradiantion**, including the extra n.
- `FxLightVectorNode` uses `dotCameraAxisZ` at `0x141995790`. It takes the dot product of the light direction and camera Z axis, clamps it to [−1, 1] and applies `acos`.
- `WindFxWindFlowVectorNode` selects `GetVelocityWithoutTurbulence` at `0x140498160` when `ignoreTurbulence` is set. No sampled graph contained this node.
- `FxDistanceNumEmitNode` reads `numOneDistanceBuffer` in `MaxCount` at `0x1419BBEE0`. The separate `Count` function at `0x1419BBD50` divides distance traveled by `correctDistance` and carries the fractional remainder forward.

### FxCameraCorrectionVectorNode

All nine names are resolved. The search combined `rotateDirectionAxis` with `Enable`, `Priority` and `Cut` based on the GZ branch that suppresses one component. The shared prefix led to `rotateDirectionAxisScaleLookUp` and `rotateDirectionAxisScaleSideTurned`. Across 1,054 instances in 530 TPP files the two scales were always 0 and 10, respectively.

The setup function at `0x1419E08C0` reads four floats in slot order 6, 7, 5, 4 and multiplies each by `rotateDirectionScaleBase`. It stores the results at offsets `0x08`, `0x0C`, `0x10` and `0x14` respectively. Slots 6 and 7 are `rotateDirectionMoveScaleSideMax` and `rotateDirectionMoveScaleZMax`. Slot 3 sets bit 0 at offset `0x1C`.

In `Compute`, the instruction at `0x1419E008F` loads the property block into R8. Only `0x1419E00E4` and `0x1419E00E7` read through that pointer, fetching `correctionType` and `positionOffsetLength`. Mode 0 calculates a direction toward the camera from the transform origin. Mode 1 includes the transformed input position when calculating that direction. Neither branch reads slots 3–5. `InitModule` at `0x1419E0890` initializes separate working data.

In GZ, registration at `0x140E92320` points to setup at `0x140E923A0`. It loads slots 3, 4 and 5 at `0x140E92493`, `0x140E92470` and `0x140E9244D`. Unlike TPP, GZ computes a correction from the change in camera direction in the nonzero modes at `0x140E91B20`. For a nonzero direction change, let `y` be the absolute Y component of its normalized vector. The weights for `rotateDirectionAxisScaleSideTurned` and `rotateDirectionAxisScaleLookUp` start at `1 - y` and `y`, respectively. If `rotateDirectionAxisEnablePriorityCut` is on, GZ zeroes the smaller weight, dropping the slot 5 weight on a tie. It keeps the surviving weight at its original magnitude. The weighted sum is multiplied by the direction change length capped at one and applied along the normalized change. Mode 2 adds the result and the previous correction to the input. The positional movement term uses slots 6 and 7 separately.

The screenshot label candidate `viewInfo` hashes to `0x0CE702F14591`. It fails both the slot 3 hash and the alphabetical upper bound `rotateDirectionMoveScaleSideMax`.

Slot 3 was on for all 266 mode 1 instances and 770 of 788 mode 0 instances. The 18 exceptions span 13 files. Fourteen feed input 3 of `FxSpriteRotShapeNode`, two feed input 3 of `FxPlaneRotShapeNode` and two have no edges. Both connections also occur with the flag on.

### Ground Zeroes comparison

The comparison used `MgsGroundZeroes.exe` (MD5 `fe7e38a4c1374d33ebc502068de08fd9`). The GZ code contains 21 of the 22 unresolved full IDs loaded by TPP. Droplet slot 2 was the exception. GZ also supplies the high 16 bits for 12 more IDs in the corresponding node setups. This brings the total to **34 of 40 unresolved IDs with full hashes**. The TPP usage counts above remain specific to TPP. Slot numbers throughout refer to the TPP tables.

Eight previously named properties also match full constants in GZ. The addresses identify the start of the load instruction.

| Node | Existing spelling | Full ID | GZ address |
|---|---|---|---|
| `TppFireMaterialNode` | `alphaTextureFile` | `0x851678D2B2EB` | `0x140BCB553` |
| `TppFireMaterialNode` | `baseDistortionSpeed` | `0xBB15257A9258` | `0x140BCB44F` |
| `TppFireMaterialNode` | `bloomColor` | `0xDA6C173519E2` | `0x140BCB12F` |
| `TppFireMaterialNode` | `bloomLuminance` | `0x83B274B8DF89` | `0x140BCB155` |
| `FxChildEmitVectorNode` | `childEffectName` | `0xCF46E4B7906D` | `0x140E94512` |
| `TppFireMaterialNode` | `colorTextureBlendRate` | `0x46949ED3A5B6` | `0x140BCB405` |
| `FxChildEmitVectorNode` | `createParticleTimeRate` | `0x0333F68E107E` | `0x140E9446D` |
| `TppFireMaterialNode` | `distortionTextureFile` | `0xB1F8FE8AE882` | `0x140BCB52F` |

## Reading the entries

Each section covers one node class. Slots start at zero. A repeated ID is the same property across classes. The values describe these samples only. Engine defaults and allowed ranges may differ. Counts in parentheses represent node instances. Floats are rounded for display. Every sampled field below held one element.

The 32-bit IDs come from [the ordered executable tables](property_ids.txt). The full ID and address columns show the first instruction that loads a matching 48-bit constant in that node's setup code in `Tpp_main_win64.exe` (MD5 `3bec8ce0e1888b14732b8486373a0093`). An address prefixed with GZ identifies a load in `MgsGroundZeroes.exe` instead. A dash means no matching load was identified in either build. Descriptions of behavior are investigation notes. Only verified spellings belong in [the name dictionary](property_names.txt).

The 3,286 property records in [TppClassDefinitions.json](../TppClassGeneration/TppClassDefinitions.json) contain 2,105 distinct names. Of these, 63 match known VFX properties. None hash to the remaining IDs. The shader identifiers checked in the local `TppShaderTracking` sources also produced no new matches.

### Full IDs with value reads

Of the 22 unresolved IDs loaded in TPP, setup reads values for 20. The other two are array length checks on graph emission slots 0 and 2. A setup read alone does not establish a visible effect. The table ranks the 20 by file coverage. Each occurrence counts one unresolved slot on one node instance.

| Node | Slots | Files | Instances | Occurrences |
|---|---|---:|---:|---:|
| `FxSoundCallProgramEffectNode` | 6, 7 | 243 | 285 | 570 |
| `FxCameraFollowVectorNode` | 2 | 58 | 100 | 100 |
| `FxTrailShapeNode` | 19 | 39 | 51 | 51 |
| `FxEffectTimeScaleVectorNode` | 1 | 30 | 80 | 80 |
| `FxSprite2DShapeNode` | 14 | 19 | 28 | 28 |
| `FxOrientationAnimeVectorNode` | 4 | 14 | 29 | 29 |
| `FxBulletLineProgramEffectNode` | 20, 23, 27, 28, 29, 63, 67, 68 | 5 | 20 | 160 |
| `TppDropletProgramEffectNode` | 2 | 3 | 3 | 3 |
| `FxCollisionCheckVectorNode` | 0 | 0 | 0 | 0 |
| `FxGraphEmitNode` | 1, 3 | 0 | 0 | 0 |
| `FxTimeCurveVectorNode` | 0 | 0 | 0 | 0 |

## FxReceiveVectorNode

1,170 node instances in 411 files.

The flag precedes `defaultVector`. All 1,170 instances have it off. Setup at `0x1419EA8F0` reads `receiveName`, `invertCameraCoordinate`, `defaultVector` and `global`. Slot 0 has no identified read. `ReceiveSignal` at `0x1419EA8C0` copies four components according to signal flags, which gives no basis for naming this table entry.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 0 | `0x9485498D` | Bool | 0 (1,170) | — | — |

## FxSoundCallProgramEffectNode

285 node instances in 243 files.

Setup at `0x1419C30C0` packs slots 6 and 7 into bits 5 and 4. At `0x1419C33F0`, the two flags can move an idle sound to the playback request state. GZ checks the same conditions at `0x140E73770`. Both unknown names sort after `enableReferenceParticleHeadPosition` and before `fadeOutCurveType`.

- Slot 6 checks for a change in the low byte of the loop counter when play mode is nonzero. `TimerObject::UpdateTime` at `0x1419AF800` increments the counter on wrap and `EffectInfo::UpdateTimer` at `0x1419AF3F0` copies it to offset `0x20`. All three enabled examples came from the same file.
- Slot 7 requires a nonempty `soundEvent` and at least one newly created particle. `EffectImpl::ProgramEffectUpdate` at `0x141994FA0` sums the emitters' creation counts and `ProgramEffectUpdater::Update` at `0x1419B03F0` passes the total at offset `0x60`. Seven examples in six files enabled this flag.

GZ loads the same full IDs at `0x140E735DA` (slot 6, mask `0x20`) and `0x140E735B0` (slot 7, mask `0x10`). Both checks run in state 0 and set state 1. Playback is attempted on a later update. Neither flag interrupts an active sound. If both conditions hold on one update, they write the same request state.

All three slot 6 examples are in `fx_tpp_itmlgtred01_s0.vfx`. Two specify events and the third has an empty `soundEvent`. Six of the seven slot 7 examples occur in graphs with `FxIntervalProbabilityEmitNode`. The exception, `fx_tpp_lgtalmred02_s0FG.vfx`, uses `FxDelayNumEmitNode`. Neither flag was enabled alongside the other in the sample set.

The SoundCall search tested loop and particle terminology with playback requests, timing, synchronization, emitter types, spelling variants and an extra pass without alphabetical bounds. Inversion for lengths 24–31 used 310 prefixes and 2,043 suffixes. No candidate from either approach supported a canonical name.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 6 | `0x119432AD` | Bool | 0 (282), 1 (3) | `0xD0DF119432AD` | `0x1419C32BE` |
| 7 | `0x6F15D5A0` | Bool | 0 (278), 1 (7) | `0x077D6F15D5A0` | `0x1419C3294` |

## FxBulletLineProgramEffectNode

20 node instances in 5 files.

The EXE bounds slot 27 to 2–256 before calculating storage. The table reports the original values, including the four occurrences of 1. Slot 24 also appears on `FxTrailShapeNode`.

All eight unresolved values read by setup reach `LocalWork::Update` at `0x14049A3A0`. Offsets below are relative to the local property block at update source offset `0x30`. The flags share byte `0xB8`. The tests on update state use a separate byte at offset `0x2C` of the object pointed to by update source offset `0x10`.

| Slot(s) | Storage | Downstream use |
|---|---|---|
| `20` | Mask `0x20` | Allows update state bit 0 to end the effect before the normal lifetime test succeeds. |
| `23` | Mask `0x40` | Allows a negative dot product to set the first component of the vector written at output offset `0x80` to one. Otherwise it is zero. |
| `27` | `0xA0` | `InitModule` at `0x140499490` and `UpdateFunc` at `0x14049B540` use the count to locate the vector buffer. Update also uses it for point iteration and interpolation. |
| `28` | `0x8C` | Orbit type 1 uses this distance in the point spacing calculation and multiplies it by the point count for a length comparison. |
| `29` | Mask `0x08` | In orbit type 1, skips overwriting the first vector when work byte `0x60` also has bit 0 set. |
| `63` | Mask `0x04` | When set, the elapsed time at work offset `0x44` advances only when update state bit 0 is set. |
| `67`, `68` | `0x60`, `0x5C` | The same dot product selects slot 67 for a negative result and 68 otherwise. The reciprocal of the selected value is written at output offset `0x124`. |

In `SetupProgramEffectModule` at `0x1404995E0`, the EXE binds the four known camera fades to material parameter 1 and the known distortion length and pixel limit to parameter 3. The three lighting rates in `Prim_Poly_BulletLine_Lit_ps.hlsl` come from parameter 2. The call at `0x14049A183` reads them from global configuration. `FxConfiguration::Init` sets all three to 1 at `0x1406E967C`.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 9 | `0x2C62EB6A` | Float | 0 (20) | — | — |
| 20 | `0xEEE69CCA` | Bool | 1 (14), 0 (6) | `0x5555EEE69CCA` | `0x140499DD2` |
| 21 | `0xBE3BD61E` | Bool | 0 (20) | — | — |
| 23 | `0x39441A80` | Bool | 1 (20) | `0x37AB39441A80` | `0x140499E96` |
| 24 | `0x612D357A` | UInt | 0 (20) | — | — |
| 27 | `0x5FEFA472` | UInt | 3 (10), 20 (4), 1 (4), 10 (1), 2 (1) | `0xA2EB5FEFA472` | `0x140499DA2` |
| 28 | `0x3A9AC68E` | Float | 3 (5), 20 (4), 40 (3), 1 (2), 30 (2), 2 (2), 5 (2) | `0xF18A3A9AC68E` | `0x140499D4D` |
| 29 | `0x302CE9CF` | Bool | 0 (14), 1 (6) | `0xCF71302CE9CF` | `0x140499D72` |
| 63 | `0x5E28DEE9` | Bool | 1 (13), 0 (7) | `0x27275E28DEE9` | `0x140499AB3` |
| 67 | `0x1B7F9286` | Float | 1 (20) | `0x2DC91B7F9286` | `0x140499E71` |
| 68 | `0xF4DA0FEC` | Float | 20 (12), 1 (7), 5 (1) | `0xBC50F4DA0FEC` | `0x140499E4C` |

## FxTrailShapeNode

51 node instances in 39 files.

Slot 19 controls whether the default position routine records another trail sample. At `0x1419D9590`, `CalcDefaultPositionVector` skips the history writes when mask `0x04` at property offset `0x5C` is set and the integer at offset `0x44` of the first input object is nonzero. This test belongs to the default routine. The dragged position routine is a separate path.

Slot 11 is shared with `FxBulletLineProgramEffectNode`. Only the trail samples contain a nonzero value.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 11 | `0x612D357A` | UInt | 0 (48), 1 (3) | — | — |
| 19 | `0xC156B9A0` | Bool | 0 (51) | `0x2CE8C156B9A0` | `0x1419D9A13` |

## FxRibbonShapeNode

43 node instances in 20 files.

Only slot 3 remains unresolved. It precedes `interpolateDetail` and is off in all 43 instances.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 3 | `0x36733712` | Bool | 0 (43) | — | — |

## FxCameraFollowVectorNode

100 node instances in 58 files.

When enabled, `Compute` at `0x1419A1DC0` removes the vertical component of the camera direction and normalizes the remaining XZ vector. This constrains the basis used to follow the camera.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 2 | `0x849D3E0C` | Bool | 0 (93), 1 (7) | `0xCE21849D3E0C` | `0x1419A2133` |

## FxEffectTimeScaleVectorNode

80 node instances in 30 files.

The integer selects when the scale is evaluated. Mode 0 uses the per-particle scale saved by `ExtendVectorInit` at `0x1419E3D10`. Mode 1 recomputes the scale from elapsed time and duration in `Compute` at `0x1419E3C40`.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 1 | `0xC7ABD8B2` | UInt | 0 (49), 1 (31) | `0x796CC7ABD8B2` | `0x1419E3E26` |

## FxOrientationAnimeVectorNode

29 node instances in 14 files.

Setup stores slot 4 in bit 0 at offset `0x2C`. In `ExtendVectorInit_Euler` at `0x1419E7580`, the disabled branch gives the whole batch the current interpolation fraction. The enabled branch starts at the previous fraction and advances by the difference divided by the number of new particles. All samples have the flag off.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 4 | `0xCF8619C3` | Bool | 0 (29) | `0x4017CF8619C3` | `0x1419E7AF6` |

## FxSprite2DShapeNode

28 node instances in 19 files.

At `0x1419D4D00`, bit 0 enables projection into screen coordinates. The code divides by the homogeneous W component, converts the result to the base resolution and adds the pixel offsets to sprite positions. Bit 1 is `frontMostDraw`.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 14 | `0x55389195` | Bool | 0 (25), 1 (3) | `0x849555389195` | `0x1419D4BB1` |

## TppFireMaterialNode

One node instance in one file.

GZ setup at `0x140BCAFE0` reads all 12 floats. The update at `0x140BCB730` writes four material parameter vectors. Their XYZ components come from slots 13–15, 16–18, 1–3 and 4–6, respectively. Each X and Y is multiplied by elapsed time and `baseDistortionSpeed`. Each Z passes through unchanged. The W components are `colorTextureBlendRate`, `alphaDistortionPower`, zero and zero. This establishes the grouping and value transformations in GZ, but does not establish the original spellings.

The sole instance has four repeated triples of (0, 0, 1). The first two triples fall between `alphaDistortionPower` and `alphaTextureFile`. The last two fall between `cameraZOffset` and `colorTextureBlendRate`. One sample cannot distinguish the controls.

The TPP node registration at `0x1407556B0` selects `SetupMaterialModule` at `0x140755390`. It reads eight known properties and skips all 12 IDs below. It binds only `textureFile` and selects shader pool index 9, registered as `Primitive_TppFxFire` in `SetupShader` at `0x140762F60`. The EXE reads `alphaDistortionPower` (`0x9267E160E0D9`) into material parameter 1.w. In `Primitive_TppFxFire_ps.hlsl` lines 3811–3821, the shader uses that component as the exponent for view-dependent alpha. The shader's local variable name does not identify another VFX property.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 1 | `0x906ECFE6` | Float | 0 (1) | `0xEE7A906ECFE6` | GZ `0x140BCB327` |
| 2 | `0xEEF8B4F9` | Float | 0 (1) | `0x603AEEF8B4F9` | GZ `0x140BCB34C` |
| 3 | `0xE60A0421` | Float | 1 (1) | `0xA325E60A0421` | GZ `0x140BCB371` |
| 4 | `0x7C16B24E` | Float | 0 (1) | `0xE7EC7C16B24E` | GZ `0x140BCB396` |
| 5 | `0x6453FFF6` | Float | 0 (1) | `0xCC166453FFF6` | GZ `0x140BCB3BB` |
| 6 | `0xCFBC2236` | Float | 1 (1) | `0x9EC2CFBC2236` | GZ `0x140BCB3E0` |
| 13 | `0xA4C70E53` | Float | 0 (1) | `0x1912A4C70E53` | GZ `0x140BCB249` |
| 14 | `0x28CB2E0A` | Float | 0 (1) | `0x567C28CB2E0A` | GZ `0x140BCB26E` |
| 15 | `0xC4D89F78` | Float | 1 (1) | `0xE629C4D89F78` | GZ `0x140BCB293` |
| 16 | `0xF453D801` | Float | 0 (1) | `0xFC9FF453D801` | GZ `0x140BCB2B8` |
| 17 | `0xB1F37320` | Float | 0 (1) | `0xD94BB1F37320` | GZ `0x140BCB2DD` |
| 18 | `0x82EE42C0` | Float | 1 (1) | `0xCBD882EE42C0` | GZ `0x140BCB302` |

## TppDropletProgramEffectNode

3 node instances in 3 files.

In `LocalWork::Update` at `0x140757340`, once the effect reaches the camera, the number of calls to `CreateRandomNormalDroplet` is the integer part of `1 + (1 - distance² / radius²) × slot 2`. The value controls how many extra droplets can appear close to the center.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 2 | `0x602939CF` | Float | 3 (2), 1 (1) | `0x21B8602939CF` | `0x1407571DD` |

## FxCollisionCheckVectorNode

No sampled instances.

Setup at `0x1419E28D0` stores the low 32 bits of the third string hash at property offset `0x10`. The separate binding at setup offset `0x4C` takes the preceding hash from property offset `0x0C`. The registered callback `ChildEmitVector::Compute` at `0x1419E2840` copies input vectors without reading the property block. Setup also sets node flag `0x800000`. No use of the third hash through that flag was identified. GZ setup at `0x140E94620` stores the third hash at offset `0x18`. Its callback at `0x140E945A0` also copies the input vectors without reading that hash.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 0 | `0x9BFBFF91` | String | — | `0xC4549BFBFF91` | `0x1419E29A1` |

## FxGraphEmitNode

No sampled instances.

Setup at `0x1419BC5B0` requires 1–31 times, equally many values and slot 3 entries, matching counts for slots 0 and 1, and matching counts for slots 2 and 3. Failure selects a one-key fallback with zero value. On success, setup reads the elements of slots 1 and 3. It adds slots 1 and 3 to the corresponding key values. In `CalculateBezier` at `0x1419BC0D0`, the first interior control value comes from slot 3 of the current key and the second comes from slot 1 of the next key. This establishes the outgoing and incoming value offsets respectively. The executable only checks the lengths of slots 0 and 2 in this setup path. GZ setup at `0x140E6C9F0` also reads the elements of slots 1 and 3 and only the counts of slots 0 and 2.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 0 | `0xA4842DF8` | Float | — | `0x47D4A4842DF8` | `0x1419BC62E` |
| 1 | `0x69639E1F` | Float | — | `0xA4BF69639E1F` | `0x1419BC65A` |
| 2 | `0x9C1E8FBF` | Float | — | `0x573D9C1E8FBF` | `0x1419BC678` |
| 3 | `0x20ABC542` | Float | — | `0xAA8D20ABC542` | `0x1419BC6A3` |
| 4 | `0x2DA33043` | UInt | — | — | — |

## FxTimeCurveVectorNode

No sampled instances.

Setup at `0x1419EBEF0` copies the integer to property offset zero, sets node flag `0x800` and registers `re::voidreturn` for compute. No downstream consumer of the integer was identified. GZ setup at `0x140E9D800` registers the empty function at `0x140140CC0` and sets the same flag.

| Slot | Table ID | Type | Values (count) | Full ID | EXE address |
|---:|---|---|---|---|---|
| 0 | `0x7482C030` | UInt | — | `0x5DA57482C030` | `0x1419EBEFD` |
