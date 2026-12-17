# TPP VFX property types for review

Reverse-engineered with GPT-6 from the TPP Windows executable and 1,188 version 2 effects (60,632 nodes). These are proposed interpretations. No new enums have been applied. Names marked **Fox** come from existing engine declarations. **Traced** means that a runtime branch, calculation or lookup table identifies the behavior. **Partial** marks an uncertain interpretation or a domain with missing values. Names for traced behavior describe what it does and may differ from the original editor.

I checked all 214 integer and existing enum fields in [nodes.json](nodes.json). The tables cover 121 occurrences of 55 candidate property names. The other 93 fields are quantities such as durations, counts, dimensions, seeds and angles. [Sample frequencies](#sample-frequencies) lists every candidate per class, including classes absent from the samples. A zero count is different from an observed value of zero.

**Recommendation** — Reuse the matching Fox enums and introduce node-specific types for the traced selectors after review. Keep distinct raw values even if the PC runtime takes the same branch. Leave unresolved fields numeric. Use a note such as “Reverse-engineered with GPT-6 from TPP. Member names describe observed behavior and may differ from the original editor.” on newly inferred types. Keep original engine declarations attributed to Fox.

## Existing engine declarations

See the [Fx enums](../../FoxKit/Assets/Fox/Fx/Generated/Enums), [Grx light enums](../../FoxKit/Assets/Fox/Grx/Generated/Enums) and [TPP probe enum](../../FoxKit/Assets/Tpp/Effect/Generated/Enums/TppLightProbe_DrawRejectionLevel.generated.cs). The root already uses its four enums. The other matches are proposals. Grx and TPP types are useful references without adding a game dependency to Fox.Fx.

| Scope and field | Values and behavior | Evidence |
|---|---|---|
| Root · `playMode` | 0 one shot, 1 loop, 2 loop with fade in and out | Fox · FxPlayModeType |
| Root · `executionPriorityType` | 0 must run, 1 normal priority | Fox · FxExecutionPriorityType |
| Root · `updateType` | 0 normal, 1 divide work across frames, 2 update at draw time | Fox · FxUpdateType |
| Root · `boundingBoxType` | 0 none, 1 time progresses while culled, 2 stop while culled | Fox · FxBoundingBoxType |
| Shapes · `boundingBoxType` | 0 manual. Only this member is declared and observed. Do not borrow the root’s 1 and 2. | Fox · FxShapeBoundingBoxType |
| Randomized nodes · `randomGatherType` | 0 automatic, 1 relative offset from the root seed, 2 absolute seed | Fox · FxRandomGatherType |
| Constant, Random, RandomGenerate · `vectorType` | 0 vector, 1 rotation, 2 color. MultipleConstant has its own domain below. | Fox · FxVectorType |
| Line, Plane, PlaneRot, Sprite, SpriteRot · `sortMode` | 0 none, 1 simple sort, 2 one-point sort, 3 local sort | Fox · FxRenderSortMode |
| PlaneRot · `rotateOrderType` | 0 ZYX, spelled `ZYX_OREDER` in the declaration. No other order established. | Fox · FxRotateOrderType |
| NumLod · `lodType` | 0 camera distance, 1 projected area, 2 priority threshold | Fox · FxCameraLodType and `141995FD0` |
| NumLod · `lodPriorityLevel` | 0–8 select numbered thresholds, 9 is LEVEL_MAX and occurs in real files. The runtime compares the current priority to the selected level. | Fox · FxLodEmitPriorityLevel |
| PointLight, SpotLight · `lodRadiusLevel` | 0–7 select radii 0.5, 1, 2, 4, 8, 16, 32, 64 respectively. This is an LOD radius, separate from the illuminated range. | Fox · PointLight and SpotLight LodRadiusLevel, traced `14023F970` |
| TppLightProbe shape and program · `drawRejectionLevel` | 0–6 select numbered culling levels, 7 disables rejection. Only the program form occurs in this corpus. | Fox · TppLightProbe_DrawRejectionLevel |

## Vector and time calculations

| Scope and field | Values and behavior | Evidence in TPP |
|---|---|---|
| Filter · `filterType` | 0 pass at creation only, 1 pass after creation only, 2 always pass. Rejected components become zero. The separate `firstLoopOnly` flag suppresses all subsequent loops. Only 0 appears in the files. | Traced · `1419E40B0`, `1419F91E0` |
| AddPool · `outputType` | 0 pooled XYZW, 1 clamped length of XYZ repeated in XYZ, 2 a scalar derived from `lengthClampMaxAlphaOut` using 1 + (a − 1)². The intended name of 2 is unclear. | Partial · `1419DF4B0` |
| CameraAngle · `calcMode` | 0 X, 1 Y, 2 Z, 3 all axes. `localCoordinate` changes the reference frame. | Traced · `1419DFA70`, `1419DFE60` |
| CameraCorrection vector · `correctionType` | 0 offset toward the camera using a shared origin, 1 recompute the camera direction for each particle position. Both use `positionOffsetLength`. | Traced · `1419E0080` |
| DragTime · `method` | 0 normalized particle time, 1 particle time scaled by lifetime, 2 effect time scaled by effect duration. Each has a linear fast path when drag and scale are both 1. | Traced · `1419E3AD0` |
| EffectTimeScale · `0xC7ABD8B2` | 0 multiply by the per-particle stored vector, 1 interpolate startScale to endScale over effect progress. The property name is unknown. | Partial · `1419E3C40` |
| Keyframe · `timeRatio` | 0 elapsed particle time, 1 normalized particle age, 2 elapsed effect time, 3 normalized effect progress. Operator 3 uses input coordinates instead. | Traced · `1419E62D0`, `1419E4A60`, `1419E47D0` |
| Keyframe · `operatorMethod` | 0 input + curve, 1 input − curve, 2 input × curve, 3 sample each channel’s curve at the corresponding input component. | Traced · `1419E4A60`, `1419E47D0` |
| Keyframe · `keyframeMethod` | Both 0 and 1 are stored. Neither evaluation path distinguishes them in the code inspected. Both use linear interpolation between keys. Leave their authoring meaning open. | Partial · `1419E62D0`, `1419E6760` |
| MultipleConstant · `vectorType` | 0 direct vector array, 1 matrix translation, 2 decomposed scale, 3 Euler rotation, 4 angle between the matrix Z axis and camera direction in radians, 5 transform a default vector by the matrix basis, 6 raw matrix Z axis. Modes 4 and 6 receive the same axis. Only 4 runs the dot product and arccosine. | Traced · `1419EDE20`, MultipleVector::Compute. Scale is inferred from matrix decomposition and downstream size inputs. |
| OrientationAnime · `animationType` | 0 sample the live input, 1 retain the input at particle creation | Traced · `1419E79B0` |
| OrientationAnime · `rotateType` | 0 Euler angles, nonzero quaternion. Only Euler occurs in the samples. A nonzero branch alone does not establish every valid ID. | Traced · `1419E79B0` |
| Orient · `calculateType` | 0 constructs a rotation from angleX/Y/Z. No other calculation or sample identified. | Partial · `1419E7D50` |
| Spread · `forceType` | 0 fixed force, 1 random force between force − forceRandomRange and force + forceRandomRange | Traced · `1419EACB0` |
| CollisionCheck · `outMode` | No samples. Setup installs the input copy routine also used by ChildEmit. No output choice was recoverable. | Partial · `1419E28D0`, `1419E2840` |
| TimeCurve · `0x7482C030` | No samples. Setup reads the word and registers an empty function. | Partial · TimeCurveVector::SetupVectorModule |
| Wind vector · `vectorOutputType` | Only 0 observed. The implementation uses wind velocity and air resistance. Setup reads no selector for other outputs. | Partial · `140497CC0`, `140497310` |

## Emission, life and motion

| Scope and field | Values and behavior | Evidence in TPP |
|---|---|---|
| IntervalEmit · `emitVersion` | 0 legacy interval path, 1 revised interval path that changes a zero-frame interval to one. Keep the distinction even for positive intervals. | Traced · `1419BCE30` |
| Graph emitter · `0x2DA33043` | No samples. Setup reads the curve arrays and pulse flag. No use of this word established. | Partial · GraphEmit::SetupEmitModule |
| Infinity · `endParticleLifeType` | 0 standard infinite life, 1 adds setup flag `0x20000`. The state callbacks are identical. End behavior of the extra flag remains open. | Partial · `1419BD600` |
| UpdateSleep · `sleepType` | 0 camera distance, 1 after generation, 2 projected camera area | Traced · `1419C3DE0` selects three named update routines |
| VelocityVerlet · `sleepType` | 0 appears to stop acceleration integration when the particle settles, 1 continues it. This concerns motion after the sleep threshold or bounce limit, separate from UpdateSleep. | Partial · `14049CA80`, `14049B590` |
| VelocityVerlet · `collisionType` | 0 skip collision queries, 1 query mask `0x04020700`, 2 query mask `0x04020500`. Mode 1 includes the extra bit `0x200`. The corresponding surface category is unresolved. | Partial · `14049C9F0` |
| Wind emitter · `emitType` | 0 accumulate emission over time at a rate proportional to wind speed and sensitivity, 1 scale the incoming count within the configured wind-speed band. Only 1 sampled. | Traced · `140497E00` |
| TppCameraShake · `emitType` | 0 trigger once on initialization, 1 reapply on each update | Traced · `1407569F0`, `140756C30` |
| TppCameraShake · `distanceDecayType` | 0 no falloff, 1 linear, 2 squared linear falloff. The linear factor is 1 − clamp(distance / limitDistance, 0, 1). | Traced · `140756910` |
| SoundCall program · `fadeOutCurveType` | 0 LOG3, 1 SINE, 2 LOG1, 3 INV_SCURVE, 4 LINEAR, 5 SCURVE, 6 EXP1, 7 SINE_RECIP, 8 EXP3, 9 CONSTANT. The sound literal table defines this order. The event path forwards the curve ID and defaults to 4. | Strong inference · `141DC93A0`, `1419C2F80` |

## Shapes and lighting

| Scope and field | Values and behavior | Evidence in TPP |
|---|---|---|
| Plane · `axisFix` | 0 use the configured plane, 1 enable camera-relative alignment. Only 1 sets the additional alignment bit. | Traced · `1419CE080`, `1419CE5F0` |
| PlaneRot · `axisFix` | 0 unconstrained, 1 camera-facing about X, 2 about Y, 3 about Z. 4 emitter Z direction with rotation and optional direction pool, 5 per-particle Y axis, 6 use the rotation input as a direction, 7 derive direction from displacement and apply rotation, 8 do the same with the Y component cleared, 9 another direction path. The exact convention for 9 remains unresolved. | Partial · `1419CB1A0`, `1419CB460`. The local camera projections use YZ, XZ and XY respectively. |
| Ribbon · `interpolateType` | 0 linear, 1 RNS spline. `interpolateDetail` is a subdivision setting. | Traced · `1419DD8D0` |
| Trail · `textureMapping` | 0 stretch across the trail, 1 repeat along the trail | Traced · `1419D9C30` |
| Trail · `attenuationMode`, `interpolationMode` | Both are 0 in every sample. No matching selector read in Trail setup. Neither can safely be named “none” from this evidence. | Partial · TrailShapeNode::SetupShapeModule |
| Trail and BulletLine · `0x612D357A` | Trail uses 0 and 1. BulletLine only uses 0. No matching branch identified. | Partial · sample comparison |
| Decal · `projectionType` | Only 1 observed. Setup stores a byte, but its meaning is unresolved. The collision-surface path is selected by shaderType 2. A positive reproject.x requests a projection again after creation. | Partial · `14199C470`, `1419B4FD0`, `1419B4A60` |
| PointLight and SpotLight · `lodFadeType` | 0 selects the LOD coefficient pair (⅓, ⅔). Both 1 and 2 select (0.1, 0.55) on PC. Preserve the two nonzero IDs. Their intended distinction is unknown. | Partial · `140240240`, `14024B7B0`, data at `142710DC8` |
| Sprite2D · `priority` | Numeric draw order. Values span 0–512 in the samples. Keep as a number. | Traced · Sprite2DShape setup and draw packet creation |
| TppLensFlare shape and program · `drawPriority` | 0 and 1 occur in the program, only 0 in the shape. The collector groups flares by material and priority. Which group draws first is unresolved. | Partial · `140752410`, `1407594C0`, `140717F70` |

The PointLight update at `1419CFBF0` reads RGB tint, temperature, deflection, intensity, then inner and outer radii. SpotLight at `1419D3470` reads RGB and intensity from one vector, uses 6500 K and zero deflection, and converts full cone angles to half angles in radians. PointLightOld has no functional update in the TPP or Ground Zeroes executables inspected. Its two unresolved inputs stay `unknown0` and `unknown1`.

## BulletLine visual effect

| Field | Values and behavior | Evidence in TPP |
|---|---|---|
| `lineOrbitType` | 0 interpolate a straight segment, 1 follow a segmented path | Traced · `14049A3A0` |
| `textureMappingType` | 0 repeat by length, 1 stretch by segment fraction. This order is reversed relative to Trail. | Traced · `14049A3A0` |
| `0x5FEFA472` | 1, 2, 3, 10, 20. The update loops over a point count minus one for the segmented path. Keep this numeric. | Traced · `1404995E0`, `14049A3A0` |
| `lineType`, `shapeType`, `smokeScatterType` | Each is 0 in all 20 nodes. Line and scatter values are copied into local data. No distinct meanings established. No clear shapeType read. | Partial · `1404995E0` |

## Rendering and shader selection

Shader numbers are local to each node. I matched the bindings to the shader pool arrays at `14198E640` (Fox) and `140762F60` (TPP). The names below shorten the common shader prefixes. A shader family can have distinct bindings for fog, shadow reception, geometry or hardware quality.

| Scope and field | Values and behavior | Evidence in TPP |
|---|---|---|
| Material and BulletLine · `blendType` | 0 likely alpha, 1 likely additive. Several paths convert this field to a single flag. The Fire setup does not visibly read it. Do not assume that all six FxRenderBlendMode values apply. | Partial · `1419BE110`, `1419C2480`, `1404995E0`, `140755390` |
| OldVersion material · `blendMode` | Candidate FxRenderBlendMode has 0 alpha, 1 add, 2 subtract, 3 multiply, 4 minimum, 5 opaque. No OldVersion samples to validate this binding. | Partial · OldVersionMaterialNode::SetupMaterialModule |
| Sprite2D · `blendMode` | Values 1 and 2 are byte arguments to a Draw2D packet command. The renderer’s mapping to blend equations is unresolved. Keep separate from OldVersion. | Partial · `1419D4D00`, `1401A1240` |
| Constant material · `shaderType` | 0 FastDraw, 1 Softblend, 2 TexAnmSoftBlend, 3 and 4 scrolling texture path, 5 CamDotNrmAlp. The distinction between 3 and 4 is unresolved. | Partial · `1419BE3C0`, `1419BE110` |
| DynamicLuminance · `shaderType` | 0 FastDraw_DL, 1 Softblend_DL, 2 TexAnmSoftBlend_DL. Trail geometry can select Trail_Softblend_DL. | Traced · `1419C1C10` |
| CameraCorrection material · `shaderType` | 0 normal-based camera alpha, 1 angle curves for size and alpha. Setup maps 2 to 1. | Traced · `1419BFA60`, `1419BF780` |
| LightInfluence · `shaderType` | 0 LitDP1, 1 LitDP2, 2 LitDP3, 3 LitD_Fast. The first three families have separate animated and shadow variants. | Traced · `1419C0470`, table `142167EC0` |
| ScrollAnimation · `shaderType` | 0 RainScroll, 1 RainScroll_Gm2_2, 2 RainScroll_DL | Traced · `1419C2280` |
| Decal · `shaderType` | 2 collision surface with Decal_Blood, 3 primitive with Decal_BloodAnm, 4 clone model. Other IDs fall through to the primitive path. Only 2 and 4 observed. | Traced · `14199C470` |
| BulletLine · `shaderType` | 0 BulletLine_Lit, 1 BulletLine, 2 BulletLine_Dist | Traced · `1404995E0` |
| OldVersion · `shaderType` | 0 Softblend, 1 TexAnmSoftBlend, 2 FastDraw, 3 Distortion, 4–16 FastDraw with differing bind data. The table does not identify distinct editor meanings for all legacy presets. | Partial · table `142168070`, no samples |
| TppLiquid2 · `shaderType` | 0 Liquid2Final or sprite equivalent, 1 Ultra variant. Only 0 observed. The Ultra path can bind a cube map. | Traced · `140753730` |
| TppSmoke · `shaderType` | 0 Sandstorm, 1 Noise | Traced · `1407559E0`, `140755790` |
| TppScattering · `shaderType` | 0 Scattering, 1 Scattering_NA. Each has a soft-blend variant. Keep the shader’s NA suffix until its authoring name is known. | Traced · `140755000`, `140754D00` |
| TppGlass · `shaderType` | 0 GlassMaterial, 1 GlassMat_col, 2 GlassMat_comref, 3 GlassMat_comref_col | Traced · `140755E60`, no samples |
| TppConstantSky · `shaderType` | 0 FastDraw_SSky on the regular path. Trail geometry can override it. Other IDs unresolved. | Partial · `1407576A0`, `140757490` |
| TppWeatherScrollAnimation · `shaderType` | Only 0 observed. The code binds RainScroll and does not read a matching shader selector. | Partial · `140758370`, `1407581B0` |

## Sample frequencies

Each entry shows the stored value followed by its number of occurrences in parentheses. Counts include replacements. A dash means that no instances were available for that class. The review includes the five unresolved integer property IDs, since a hash alone cannot tell us whether a field selects a mode. Values for ordinary numeric settings such as frame counts, number of bounces and random seeds are excluded.

| Node class | Field | Observed values (occurrences) |
|---|---|---|
| FxAddPoolVectorNode | `outputType` | 0 (36), 1 (6) |
| FxApplyRandomVectorNode | `randomGatherType` | 0 (83), 1 (6), 2 (1) |
| FxBulletLineProgramEffectNode | `blendType` | 0 (9), 1 (11) |
| FxBulletLineProgramEffectNode | `0x612D357A` | 0 (20) |
| FxBulletLineProgramEffectNode | `0x5FEFA472` | 1 (4), 2 (1), 3 (10), 10 (1), 20 (4) |
| FxBulletLineProgramEffectNode | `lineOrbitType` | 0 (8), 1 (12) |
| FxBulletLineProgramEffectNode | `lineType` | 0 (20) |
| FxBulletLineProgramEffectNode | `randomGatherType` | 0 (20) |
| FxBulletLineProgramEffectNode | `shaderType` | 0 (8), 1 (12) |
| FxBulletLineProgramEffectNode | `shapeType` | 0 (20) |
| FxBulletLineProgramEffectNode | `smokeScatterType` | 0 (20) |
| FxBulletLineProgramEffectNode | `textureMappingType` | 0 (5), 1 (15) |
| FxCameraAngleVectorNode | `calcMode` | 1 (9), 2 (86) |
| FxCameraCorrectionMaterialNode | `blendType` | 0 (2), 1 (3) |
| FxCameraCorrectionMaterialNode | `shaderType` | 0 (1), 1 (4) |
| FxCameraCorrectionVectorNode | `correctionType` | 0 (788), 1 (266) |
| FxCloneShapeNode | `boundingBoxType` | 0 (172) |
| FxCollisionCheckVectorNode | `outMode` | — |
| FxConstVectorNode | `vectorType` | 0 (3,930), 1 (582), 2 (430) |
| FxConstantMaterialNode | `blendType` | 0 (94), 1 (226) |
| FxConstantMaterialNode | `shaderType` | 0 (153), 1 (134), 2 (29), 3 (3), 5 (1) |
| FxDecalShapeNode | `boundingBoxType` | 0 (13) |
| FxDecalShapeNode | `projectionType` | 1 (13) |
| FxDecalShapeNode | `shaderType` | 2 (8), 4 (5) |
| FxDelayNumEmitNode | `randomGatherType` | 0 (341), 1 (48), 2 (5) |
| FxDragTimeVectorNode | `method` | 0 (248), 1 (1,975), 2 (2) |
| FxDynamicLuminanceMaterialNode | `blendType` | 0 (725), 1 (767) |
| FxDynamicLuminanceMaterialNode | `shaderType` | 0 (560), 1 (651), 2 (281) |
| FxEffectTimeScaleVectorNode | `0xC7ABD8B2` | 0 (49), 1 (31) |
| FxGraphEmitNode | `0x2DA33043` | — |
| FxInfinityLifeNode | `endParticleLifeType` | 0 (528) |
| FxInputFilterVectorNode | `filterType` | 0 (46) |
| FxIntervalProbabilityEmitNode | `emitVersion` | 0 (2,269), 1 (698) |
| FxIntervalProbabilityEmitNode | `randomGatherType` | 0 (2,013), 1 (647), 2 (307) |
| FxKeyframeVectorNode | `keyframeMethod` | 0 (3,146), 1 (15) |
| FxKeyframeVectorNode | `operatorMethod` | 0 (196), 1 (1), 2 (2,819), 3 (145) |
| FxKeyframeVectorNode | `timeRatio` | 0 (67), 1 (2,572), 2 (44), 3 (478) |
| FxLightInfluenceMaterialNode | `shaderType` | 0 (447), 1 (100), 2 (38), 3 (15) |
| FxLineShapeNode | `boundingBoxType` | — |
| FxLineShapeNode | `sortMode` | — |
| FxLocusBladeShapeNode | `boundingBoxType` | — |
| FxModelPrimitiveShapeNode | `boundingBoxType` | 0 (30) |
| FxModelShapeNode | `boundingBoxType` | 0 (53) |
| FxModuleGraph | `boundingBoxType` | 0 (997), 1 (109), 2 (82) |
| FxModuleGraph | `executionPriorityType` | 0 (80), 1 (1,108) |
| FxModuleGraph | `playMode` | 0 (497), 1 (515), 2 (176) |
| FxModuleGraph | `updateType` | 0 (679), 1 (387), 2 (122) |
| FxMultipleVectorNode | `vectorType` | 0 (40), 1 (25), 2 (9), 3 (4), 4 (5), 5 (2), 6 (1) |
| FxNumLodEmitNode | `lodPriorityLevel` | 1 (9), 2 (11), 3 (16), 4 (7), 5 (2), 6 (1), 8 (1), 9 (47) |
| FxNumLodEmitNode | `lodType` | 0 (49), 1 (6), 2 (39) |
| FxOldVersionMaterialNode | `blendMode` | — |
| FxOldVersionMaterialNode | `shaderType` | — |
| FxOrientationAnimeVectorNode | `animationType` | 0 (28), 1 (1) |
| FxOrientationAnimeVectorNode | `rotateType` | 0 (29) |
| FxOrientationVectorNode | `calculateType` | — |
| FxOscillateVectorNode | `randomGatherType` | 0 (6) |
| FxPlaneRotShapeNode | `axisFix` | 0 (239), 2 (52), 3 (97), 4 (110), 5 (7), 6 (4), 7 (157), 8 (1) |
| FxPlaneRotShapeNode | `boundingBoxType` | 0 (667) |
| FxPlaneRotShapeNode | `rotateOrderType` | 0 (667) |
| FxPlaneRotShapeNode | `sortMode` | 0 (67), 1 (127), 2 (473) |
| FxPlaneShapeNode | `axisFix` | 0 (59), 1 (7) |
| FxPlaneShapeNode | `boundingBoxType` | 0 (66) |
| FxPlaneShapeNode | `sortMode` | 1 (4), 2 (62) |
| FxPointLightShapeNode | `boundingBoxType` | 0 (128) |
| FxPointLightShapeNode | `lodFadeType` | 0 (121), 1 (4), 2 (3) |
| FxPointLightShapeNode | `lodRadiusLevel` | 0 (9), 1 (4), 2 (7), 3 (92), 4 (14), 5 (2) |
| FxPointLightShapeNodeOld | `boundingBoxType` | — |
| FxRandomGenerateVectorNode | `randomGatherType` | 0 (14) |
| FxRandomGenerateVectorNode | `vectorType` | 0 (14) |
| FxRandomLifeNode | `randomGatherType` | 0 (965), 1 (122), 2 (88) |
| FxRandomVectorNode | `randomGatherType` | 0 (7,546), 1 (1,820), 2 (1,144) |
| FxRandomVectorNode | `vectorType` | 0 (7,683), 1 (2,695), 2 (132) |
| FxReceiveLifeNode | `randomGatherType` | 0 (5) |
| FxRibbonShapeNode | `boundingBoxType` | 0 (43) |
| FxRibbonShapeNode | `interpolateType` | 0 (31), 1 (12) |
| FxRopeLineShapeNode | `boundingBoxType` | — |
| FxScrollAnimationMaterialNode | `blendType` | 0 (1), 1 (13) |
| FxScrollAnimationMaterialNode | `shaderType` | 0 (5), 1 (1), 2 (8) |
| FxSoundCallProgramEffectNode | `fadeOutCurveType` | 2 (1), 3 (1), 4 (268), 5 (2), 6 (6), 8 (7) |
| FxSoundCallShapeNode | `boundingBoxType` | 0 (3) |
| FxSpotLightShapeNode | `boundingBoxType` | 0 (42) |
| FxSpotLightShapeNode | `lodFadeType` | 0 (37), 1 (5) |
| FxSpotLightShapeNode | `lodRadiusLevel` | 1 (8), 2 (4), 3 (16), 4 (11), 5 (1), 7 (2) |
| FxSpreadVectorNode | `forceType` | 0 (240), 1 (1,376) |
| FxSpreadVectorNode | `randomGatherType` | 0 (403), 1 (734), 2 (479) |
| FxSprite2DShapeNode | `blendMode` | 1 (21), 2 (7) |
| FxSprite2DShapeNode | `boundingBoxType` | 0 (28) |
| FxSprite2DShapeNode | `priority` | 0 (9), 4 (1), 10 (7), 11 (6), 199 (2), 204 (2), 512 (1) |
| FxSpriteRotShapeNode | `boundingBoxType` | 0 (1,921) |
| FxSpriteRotShapeNode | `sortMode` | 0 (131), 1 (1,056), 2 (600), 3 (134) |
| FxSpriteShapeNode | `boundingBoxType` | 0 (117) |
| FxSpriteShapeNode | `sortMode` | 1 (72), 2 (45) |
| FxTimeCurveVectorNode | `0x7482C030` | — |
| FxTrailShapeNode | `attenuationMode` | 0 (51) |
| FxTrailShapeNode | `boundingBoxType` | 0 (51) |
| FxTrailShapeNode | `interpolationMode` | 0 (51) |
| FxTrailShapeNode | `0x612D357A` | 0 (48), 1 (3) |
| FxTrailShapeNode | `textureMapping` | 0 (51) |
| FxUVAnimeIntervalVectorNode | `randomGatherType` | 0 (1,128), 1 (121), 2 (96) |
| FxUVMapRandomVectorNode | `randomGatherType` | 0 (554), 1 (19), 2 (35) |
| FxUpdateSleepControlNode | `sleepType` | 0 (20), 1 (6), 2 (7) |
| FxVelocityVerletVectorNode | `collisionType` | 0 (11), 1 (3), 2 (23) |
| FxVelocityVerletVectorNode | `sleepType` | 0 (28), 1 (9) |
| FxWindEmitNode | `emitType` | 1 (5) |
| TppCameraShakeProgramEffectNode | `distanceDecayType` | 1 (5), 2 (72) |
| TppCameraShakeProgramEffectNode | `emitType` | 0 (72), 1 (5) |
| TppConstantSkyMaterialNode | `shaderType` | 0 (2) |
| TppFireMaterialNode | `blendType` | 0 (1) |
| TppGlassMaterialNode | `shaderType` | — |
| TppLensFlareProgramEffectNode | `drawPriority` | 0 (81), 1 (1) |
| TppLensFlareShapeNode | `boundingBoxType` | 0 (13) |
| TppLensFlareShapeNode | `drawPriority` | 0 (13) |
| TppLightProbeProgramEffectNode | `drawRejectionLevel` | 1 (2), 4 (1), 7 (11) |
| TppLightProbeShapeNode | `boundingBoxType` | — |
| TppLightProbeShapeNode | `drawRejectionLevel` | — |
| TppLiquidMaterial2Node | `shaderType` | 0 (317) |
| TppScatteringMaterialNode | `shaderType` | 0 (4), 1 (4) |
| TppSmokeMaterialNode | `shaderType` | 0 (10), 1 (1) |
| TppWeatherScrollAnimationMaterialNode | `blendType` | 1 (2) |
| TppWeatherScrollAnimationMaterialNode | `shaderType` | 0 (2) |
| WindFxVectorNode | `vectorOutputType` | 0 (183) |
