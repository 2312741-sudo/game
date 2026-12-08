# Hướng Dẫn Thuyết Trình & Bảo Vệ Đồ Án Nhóm — **TRẠM CHANH**

> **Môn học:** Phát triển Ứng dụng Game Nâng cao  
> **Engine & Render Pipeline:** Unity 6 · Universal Render Pipeline (URP) · Tỉ lệ chuẩn `1 Unity unit = 1 meter`  
> **Scene chính:** `Assets/TramChanh/Scenes/Gameplay/SCN_TramChanh_Main.unity`  
> **Mục tiêu tài liệu:** Trang bị trọn bộ kịch bản chia vai 4 thành viên (8–10 phút), kịch bản Demo trực tiếp 5 phút, bảng phím tắt bảo vệ, bản đồ ánh xạ Bài 3–Bài 8 và 16 câu hỏi vấn đáp chuẩn xác để nhóm tự tin bảo vệ đạt **9.5–10 điểm**.

---

## Phần 1: Tổng quan dự án & Điểm nhấn đạt điểm cao (9.5–10 điểm)

### 1.1. Ý tưởng & Bối cảnh bản sắc Việt Nam
**Trạm Chanh** là game mô phỏng quản lý & pha chế góc nhìn thứ nhất/ba (bấm `[V]` chuyển đổi) lấy bối cảnh quán trà chanh & bánh lăn nướng vỉa hè trên con phố đêm Việt Nam dài **500 m**, mở cửa từ **18:00 đến 24:00**:
- **Xe đẩy quầy chuẩn kích thước thực tế (`GT-001`):** Prefab `PF_Stall_TramChanh` rộng `1.8 m` × sâu `0.8 m` × cao `~2.2 m` (mặt bàn `1.0 m`), gắn biển hiệu mới `PF_Sign_TramChanh_New`, giá treo túi trà đỏ, vỉ nướng bánh Elmich, thùng đá, quầy giao (`ReadyCounterPoint`) và 10 bộ bàn két nhựa vàng bên lề đường cùng điểm đón khách đi xe máy (`VehicleOrderPoint`).
- **Thực đơn & Tiến trình sao (1★ → 5★):** Khởi đầu 1★ với **Trà Olong - Chanh tươi** (20.000đ) và **Bánh lăn nướng Truyền Thống** (20.000đ); mở khóa dần các vị trà **Chanh dây (2★), Xoài (3★), Đào (4★), Quả mọng & Mãng cầu (5★)** giá 30.000đ, thuê Nhân viên phụ ở 3★ và đón Nhà phê bình ẩm thực.
- **6 Sự kiện đêm (`NightEvent` trong `NightPlan.cs`):** `Clear` (Trời quang), `Rain` (Đêm mưa), `HotNight` (Đêm nóng — tốn gấp đôi đá), `PowerCut` (Mất điện 21:00–21:20), `Festival` (Hội phố 20:00–21:00 — khách ùa đến với `ArrivalScale = 0.4`), `Inspector` (Thanh tra vệ sinh từ ngày 4).

### 1.2. Các điểm nhấn kỹ thuật giúp thuyết phục hội đồng chấm điểm tối đa
1. **Kiến trúc chuẩn công nghiệp (Pure C# Domain + Thin MonoBehaviour Layer):**
   - Toàn bộ state machine & nghiệp vụ (`OrderService`, `DrinkPreparation`, `CakePreparation`, `GrillModel`, `AudioMixModel`, `DragSession`, `DragRules`, `AnimalBrain`, `DebrisBudget`) viết bằng **Pure C#**, tách rời hoàn toàn khỏi `MonoBehaviour`, giao tiếp qua `IEventBus` (sự kiện kiểu `readonly struct`) và `IGameClock` (`UnityGameClock` khi chạy thật / `ManualClock` khi test), đăng ký tập trung tại `ServiceRegistry` trong `TramChanhMainBootstrap`.
   - Nhờ tách lớp triệt để, dự án chạy được **1.056 EditMode unit tests** và **7 PlayMode integration tests** tự động xác minh từ quy trình pha chế (`GT-001`…`GT-008`) đến AI, Vật lý, Audio, UI Drag-Drop và Terrain.
2. **Xử lý tận gốc Rigging, Skin Weights, Bindpose & 2-Bone IK (`PeoplePostureAuthor.cs`):**
   - Không dùng animation méo hoặc trượt chân: công cụ Editor tự động căn chỉnh skeleton, sửa trọng số (`boneWeights`) ở bàn tay & dải khuỷu mượt `SmoothStep`, tính lại chính xác ma trận `mesh.bindposes` cho toàn bộ **18 mesh nhân vật** (`M_Person_01..06_LOD0..2`), và dựng 9 clip bằng giải tích **2-Bone IK** (`SolveArmIK`, `SolveWalkLeg`, `SolveLegIKWorld`).
   - Kết quả đo thực tế: độ trượt chân khi đi bộ (`AN_Person_Walk`, Test03) chỉ còn **2.1 mm** (ngưỡng chuẩn $\le 10.0$ mm), tư thế ngồi ghế nhựa thấp đạt góc gối **88.0°**, tay nắm ghi-đông và chân đặt sàn xe máy khớp hình học tuyệt đối.
3. **Đồ họa URP bán thực tế ban đêm & UI Smoked Night-Glass:**
   - `TramChanhProjectSetup.cs` cấu hình `URP_TramChanh` với **MSAA 4x**, **Soft Shadows** (2 cascades, `shadowDistance = 40 m`) và **SSAO** (`ScreenSpaceAmbientOcclusion`).
   - `VisualPolishUpgrader.cs` làm mượt pháp tuyến theo góc gấp **68°** (`SmoothMeshNormalsByCrease(mesh, 68f)` + `RecalculateTangents`), nâng cấp **128 PBR materials** với 7 normal map vi chi tiết (`PBR_Pro/`), shader nước phản chiếu `TramChanh/RealisticPuddle` cho `MAT_Puddle_Water.mat`, và `ReflectionProbe` (`RP_Stall`, HDR 128 px).
   - Toàn bộ HUD & Menu (`UiStyle.cs`, `HudTheme.cs`) dùng giao diện **Smoked Night-Glass** với skin 9-slice (`UI_Card_Glass`, `UI_Card_Modal`, `UI_Pill_Glass`).
4. **Phủ trọn vẹn Bài 3 → Bài 8 + Hệ thống Demo bảo vệ chuyên nghiệp:**
   - Có đầy đủ Terrain 2 đầu phố (Bài 3), Physics/Joints/Triggers/Material (Bài 4 & 6), UI Toolkit nâng cao + Drag-Drop + `PlayerPrefs` (Bài 5), Audio Mixer + thang dB + 13 clip âm thanh (Bài 5 & 6), Particle System + Collision Planes + Sub-Emitter + Trail/Line Renderer (Bài 7), và AI động vật phố FSM + VisionCone + A* + Steering + 4 tầng LOD (Bài 8), kèm bộ phím Demo **`F5`–`F9`** trình diễn tức thì trước hội đồng.

---

## Phần 2: Kịch bản chia vai thuyết trình cho nhóm 4 thành viên (8–10 phút)

> **Nguyên tắc phối hợp:** 1 bạn cầm chuột/phím đứng máy chạy sẵn `SCN_TramChanh_Main` ở Play Mode (hoặc chuyển nhanh giữa slide ảnh Before/After và màn hình Unity Game View). Tổng thời gian mục tiêu: **9 phút** (cộng 1 phút dự phòng chuyển cảnh).

### Thành viên 1 — Ý tưởng, Cốt truyện, Gameplay & UI Smoked Night-Glass (2.0 phút)
- **Trọng tâm:** Giới thiệu bối cảnh quán trà chanh phố đêm Việt Nam, luồng chơi 4 bước, Sổ tay mở đầu (`StoryBook` / `StoryIntroPanel`), Thẻ hướng dẫn đơn đầu (`FirstNightGuideModel` + `FirstNightGuideView`), giao diện **Smoked Night-Glass** (`UiStyle`, `HudTheme`) và cơ chế lưu cài đặt `PlayerPrefs`.
- **Thao tác bấm trên màn hình:**
  1. Ở Màn hình Tiêu đề hoặc nhấn **`H`** để bật `StoryIntroPanel`, lật nhanh qua 5 trang (Chương I, Chương II, Hướng dẫn 1/3 → 3/3).
  2. Đóng sổ tay, chỉ góc dưới phải màn hình (`FirstNightGuideView`) khi đang ở đơn đầu tiên.
  3. Di chuột/đi tới 1 bàn (`WASD`), bấm **`E`** nhận đơn → Nhập đơn → Gửi tới quầy; chỉ qua giá trà đỏ và vỉ nướng bánh (`[R]`) + đồng hồ **18:00–24:00** góc trên.
  4. Nhấn **`Esc`** mở `PauseMenu` để thấy nền kính khói `UI_Card_Modal` và các thanh trượt cài đặt.
- **Lời thoại mẫu (nói tự nhiên):**
  > *"Kính chào thầy cô, hôm nay nhóm em xin trình bày đồ án **Trạm Chanh** — tựa game mô phỏng quán trà chanh và bánh lăn nướng vỉa hè trên con phố đêm 500 m, làm trên Unity 6 URP. Ngay khi người chơi mới vào game lần đầu, hệ thống tự kiểm tra cờ `TramChanh_IntroSeen` qua `PlayerPrefs` để mở Sổ tay cốt truyện 5 trang `StoryIntroPanel`, giới thiệu hành trình từ 1★ lên 5★ và bảng điều khiển. Trong quá trình bán hàng từ 18:00 đến 24:00, người chơi vừa đóng vai chạy bàn nhận đơn ở bàn két nhựa hoặc xe máy (`E`), vừa tự tay pha trà ô long và nướng bánh lăn (`R`) rồi giao đúng khách trước khi thanh kiên nhẫn cạn. Để hỗ trợ người mới, tụi em làm thẻ hướng dẫn tương tác `FirstNightGuideView` tự cập nhật theo đúng `IOrderService` qua `IEventBus`. Toàn bộ HUD và Menu được thiết kế theo phong cách Smoked Night-Glass bằng UI Toolkit và 9-slice skin trong `UiStyle.cs`, đồng thời mọi tùy chọn âm lượng, độ nhạy chuột, gợi ý phím và chất lượng đồ họa đều lưu bền vững qua `PlayerPrefsSettingsStore`. Tiếp theo bạn [Tên TV2] sẽ trình bày phần Đồ họa 3D, Terrain và Kỹ thuật Rigging/IK."*

---

### Thành viên 2 — Đồ họa 3D URP, PBR, Terrain (Bài 3) & Kỹ thuật Rigging / 2-Bone IK (2.5 phút)
- **Trọng tâm:** Cấu hình URP (`MSAA 4x`, Soft Shadows, `SSAO`), nâng cấp **128 PBR materials** và làm mượt pháp tuyến **68°** (`VisualPolishUpgrader.cs`), dựng **Terrain 2 đầu phố** (Bài 3 — `TerrainBuilder.cs` & `TerrainBuilderMath.cs`), và công trình sửa lỗi skinning/bindpose trên **18 mesh** + **2-Bone IK** (`PeoplePostureAuthor.cs`) kèm ảnh Before/After.
- **Thao tác bấm trên màn hình:**
  1. Chiếu cặp ảnh **Before / After** tư thế ngồi ghế nhựa (`Postures_Before/04_Sit_Side34.png` vs `VisualOverhaul/01a_Sit_PF02_Table.png`) và lái xe máy (`Postures_Before/07_Rider01_Side.png` vs `VisualOverhaul/02a_Rider01_Side_34.png`).
  2. Trong Unity (hoặc Game View), bấm **`V`** đổi sang góc nhìn thứ 3 để quan sát nhân vật, ánh sáng bóng mềm, mặt vũng nước phản chiếu (`MAT_Puddle_Water`), và chỉ ra khu vực Terrain ngoại ô phía sau cổng phố (`StreetEndTerrains` tại $x = \pm 256$).
  3. (Nếu ở Editor Scene View) mở `StreetEndTerrains > Terrain_StreetEnd_East` chỉ nhanh 3 Terrain Layer (`Dirt/Grass/Gravel`), cây `PF_StreetTree`, cỏ detail và `Draw Instanced`.
- **Lời thoại mẫu (nói tự nhiên):**
  > *"Về phần đồ họa và môi trường Bài 3: con phố 500 m dùng mesh cố định, còn phía ngoài hai cổng ở tọa độ $x = \pm 256$ được nhóm dựng bằng **Unity Terrain** thật (`Terrain_StreetEnd_West` và `East`, dài 96 m × rộng 100 m) thông qua công cụ `TerrainBuilder`. Địa hình sinh bằng nhiễu fBm 4 tầng, khóa dải tiếp giáp đường ở mức `FlatNormalized = 0.5` ($y = 0$) để khớp kín mặt đường không bị hở hay bậc gờ; tự động tô 3 Terrain Layer (đất, cỏ, sỏi) theo độ dốc và độ cao, rải tối đa 40 cây `PF_StreetTree` và cỏ billboard, bật `Draw Instanced` và giới hạn `Detail Distance = 40 m` để tối ưu dưới lớp sương mù đêm.*
  > *Về chất lượng hình ảnh URP, `TramChanhProjectSetup` bật MSAA 4x, Soft Shadows và SSAO; còn `VisualPolishUpgrader` làm mượt pháp tuyến ở góc gấp **68°** cho mesh nhân vật và áp normal map vi chi tiết lên **128 PBR materials** (vải cotton, thép xước, gỗ sơn, gạch vỉa hè, nhựa đường ướt). Đặc biệt, như thầy cô thấy trên ảnh Before/After, trước đây nhân vật bị gãy khuỷu tay, bàn tay gán nhầm xương và chân trượt khi đi. Nhóm đã viết `PeoplePostureAuthor.RepairCharacterRigsAndMeshes` để căn lại xương, pha mượt trọng số vùng khuỷu và tính lại chính xác ma trận `bindposes` trên **18 mesh** (`M_Person_01..06_LOD0..2`), sau đó dựng lại toàn bộ animation bằng **2-Bone IK** giải tích. Nhờ vậy góc gối ngồi đạt chuẩn **88.0°**, tay ôm vừa ghi-đông xe máy và sai số trượt chân đi bộ giảm xuống chỉ còn **2.1 mm**."*

---

### Thành viên 3 — Vật lý (Bài 4 & 6), Hệ thống hạt (Bài 7) & Audio Mixer (2.5 phút)
- **Trọng tâm:** Vật lý tương tác (`CharacterController` vs `Rigidbody`, `PM_Debris` với `BounceCombine = Maximum`, `HingeJoint`, `SpringJoint`, `Kinematic Trigger`), Hiệu ứng Bài 7 (Mưa + Collision Planes + Sub-Emitter, hơi vỉ nướng theo sự kiện, Trail đèn hậu, LineRenderer dây điện Catenary) và Audio Mixer 3 nhóm + công thức decibel `20 * log10(v)`.
- **Thao tác bấm trên màn hình:**
  1. Nhấn **`F8`** để kích hoạt lắc biển treo (`HingeJoint`) & bóng đèn (`SpringJoint`) trên mái quầy và ném rác vật lý nảy trên vỉa hè (`PM_Debris`).
  2. Đi qua vũng nước để thấy hiệu ứng bắn nước từ Kinematic Trigger (`PuddleSplashTrigger`).
  3. Nhấn **`F5`** bật Mưa VFX (`PF_NightEffects`), nhìn xuống mặt đường thấy tia nước bắn lên (`Sub-Emitter` `Splash`), chỉ vào vỉ nướng thấy hơi bốc lên (`PF_FX_Steam_Grill`) và dây điện võng trên quầy (`PF_FX_PowerCord`) + xe máy chạy qua để lại vệt đèn hậu đỏ (`PF_FX_Taillight`).
  4. Nhấn **`Esc`** kéo 3 thanh trượt **Âm lượng / Âm hiệu ứng / Âm nền** (`MasterVolume`, `SfxVolume`, `AmbientVolume`) để nghe tiếng phố đêm `amb_street_night` và SFX quầy thay đổi mượt theo thang logarit.
- **Lời thoại mẫu (nói tự nhiên):**
  > *"Ở phần Vật lý Bài 4 & 6, nhân vật người chơi di chuyển bằng `CharacterController` (không gắn Rigidbody), nên để trigger vũng nước `PuddleSplashTrigger` phát hiện được người chơi đúng theo quy tắc ma trận va chạm của Unity, nhóm đặt **Kinematic Rigidbody** lên chính trigger vũng nước. Khi người chơi bỏ món thừa, `DiscardedPropSpawner` tạo bản sao vật lý chỉ gồm mesh, `BoxCollider` và `Rigidbody` (`ContinuousDynamic`, giới hạn tối đa 8 rác nhờ `DebrisBudget`), dùng Physics Material `PM_Debris` với `Bounciness = 0.35` và đặc biệt đặt **`BounceCombine = Maximum`** để thắng chế độ `Average` mặc định của mặt đường, giúp rác nảy tự nhiên mà không phải sửa material sàn. Trên mái quầy, biển treo dùng **`HingeJoint`** giới hạn góc $\pm 30^\circ$, còn bóng đèn dùng **`SpringJoint`** ($k = 40\text{ N/m}$, `Damper = 4`) nhận xung lực gió và va chạm nhẹ — như thầy cô thấy khi em bấm `F8`.*
  > *Sang Bài 7 về Hệ thống hạt và hiệu ứng: khi em bấm `F5` bật mưa, `PF_NightEffects` dùng `Stretched Billboard` mô phỏng trong `World Space` bám theo đầu người chơi, va chạm với đất bằng **Collision Planes** (rẻ hơn World Collider rất nhiều) và kích hoạt **Sub-Emitter** `Splash` với xác suất 15%. Hơi vỉ nướng `PF_FX_Steam_Grill` tự bật theo `GrillSteamTracker` và bắn burst `Emit(14)` đúng lúc lật bánh; đèn hậu xe máy dùng `TrailRenderer` tự xóa vệt khi xe dịch chuyển tức thời (`TrailResetRule`); dây nguồn quầy dùng `LineRenderer` tính theo đường cong xích **Catenary** thật 24 đoạn.*
  > *Cuối cùng là hệ thống Âm thanh với `AM_TramChanh.mixer` gồm 3 nhóm `Master`, `Sfx` (nhận 12 clip `sfx_*` qua pool 8 `AudioSource`), và `Ambient` (nhận `amb_street_night`). Vì tai người nghe theo thang logarit, `AudioDecibel.LinearToDb` quy đổi thanh trượt $0..1$ sang decibel bằng công thức $20 \cdot \log_{10}(v)$ và chặn mức im lặng tại `-80 dB` để tránh lỗi $\log(0)$."*

---

### Thành viên 4 — AI Động vật phố (Bài 8), Drag-Drop UI Toolkit (Bài 5), Tests & Profiler (2.0 phút)
- **Trọng tâm:** Kiến trúc 3 lớp AI (`Perception` → `FSM 6 trạng thái` → `A* Waypoint + SeparationSteering`), **4 tầng AI LOD**, cơ chế Kéo-Thả UI Toolkit (`DragCardManipulator` + `CapturePointer`) ở màn Nhà cung cấp, và tổng kết Kiểm thử tự động + Số liệu Profiler thực tế.
- **Thao tác bấm trên màn hình:**
  1. Nhấn **`F7`** bật nhãn trạng thái AI trên đầu các con vật phố (chó, mèo, gà, bồ câu), đi lại gần một con vật để nó chuyển từ `Idle/Wander` sang `Investigate` hoặc `Flee` → `Rest`.
  2. Nhấn **`F9`** chuyển nhanh qua Tổng kết ngày (`DaySummaryPanel`) → bấm tiếp tục sang màn hình **Nhà cung cấp (`SupplierPanel`)**.
  3. Kéo một thẻ nguyên liệu (ví dụ **Đá**) giữ chuột lướt qua vùng trống vào ô **Giỏ mua** (sáng xanh lá → thả để mua thành công) và kéo thử một thẻ không đủ tiền/sao (sáng đỏ → thả ra để ghost bay ngược về vị trí cũ).
  4. Chuyển nhanh sang bảng số liệu Kiểm thử & Profiler (Phần 6).
- **Lời thoại mẫu (nói tự nhiên):**
  > *"Phần cuối cùng là AI Động vật phố Bài 8 và Kéo-Thả UI Toolkit Bài 5. Như thầy cô thấy trên đầu các chú chó, mèo, gà khi em bật `F7`: AI được tách 3 lớp độc lập. Lớp Cảm nhận dùng `VisionCone` kết hợp `PhysicsLineOfSight` (`RaycastNonAlloc` không cấp phát bộ nhớ) để nhìn, cộng với vùng nghe xuyên tường và đánh hơi bàn có đồ ăn. Lớp Quyết định chạy máy trạng thái hữu hạn **FSM 6 trạng thái**: `Idle`, `Wander`, `Investigate`, `Beg`, `Flee` và `Rest`, trong đó `Flee` là phản xạ ưu tiên cao nhất. Lớp Chuyển động dùng thuật toán **A\*** trên đồ thị `WaypointGraph` có sẵn kết hợp `SeparationSteering` né người chơi và xe máy. Để giữ FPS cao khi có nhiều động vật, `AnimalLod` chia **4 tầng LOD** (`Near ≤ 12 m`, `Mid ≤ 30 m`, `Far ≤ 60 m`, `Dormant > 60 m`) giãn tần suất cập nhật AI ở xa.*
  > *Khi em bấm `F9` vào màn Nhà cung cấp giữa hai đêm, người chơi có thể kéo thả thẻ hàng vào Giỏ mua. Khác với uGUI dùng `IDropHandler`, UI Toolkit không có sẵn sự kiện này nên nhóm tự cài `DragCardManipulator` dùng `PointerDownEvent` + `CapturePointer` để giữ luồng sự kiện khi chuột rời khỏi thẻ, đặt ngưỡng **6 px** phân biệt bấm với kéo, tạo nhãn ghost `pickingMode = Ignore` để không che tia chuột, và hit-test ô nhận bằng `worldBound.Contains`. Toàn bộ logic mua đi qua đúng hàm `DragRules` + `Supplier.TryBuyPack` của Core nên không bao giờ lệch luật với nút bấm truyền thống.*
  > *Về kiểm chứng kỹ thuật, toàn bộ hệ thống đã vượt qua **1.056 EditMode tests** và **7 PlayMode tests**, đạt thông số Profiler ổn định như bảng kết quả của nhóm. Nhóm em xin kết thúc phần trình bày và rất mong nhận được câu hỏi vấn đáp từ thầy cô."*

---

## Phần 3: Kịch bản Demo trực tiếp 5 phút & Bảng phím tắt bảo vệ (Cheat Sheet)

### 3.1. Lịch trình Demo trực tiếp 5 phút (Chạy trong `SCN_TramChanh_Main`)

| Mốc thời gian | Thao tác thực hiện | Điều cần chỉ cho hội đồng thấy |
|---|---|---|
| **0:00 – 1:00** | Bấm **Chơi** (hoặc nhấn **`H`**) → Lướt `StoryIntroPanel` → Đi quanh quầy (`WASD`, `V`) | Sổ tay 5 trang, HUD Smoked Night-Glass, quầy chuẩn 1.8×0.8 m, bảng hiệu mới, bóng đèn mềm & PBR vũng nước/quầy, Terrain cuối phố. |
| **1:00 – 2:00** | Tới bàn bấm **`E`** nhận đơn → Pha trà ở giá đỏ (`E`/`F`) hoặc Nướng bánh (`R`) → Đặt lên Quầy giao (`E`) → Giao bàn (`E`) | Thẻ hướng dẫn `FirstNightGuideView` tự nhảy bước; âm thanh `sfx_order_received`, `sfx_pour`, `sfx_ice`, `sfx_ready`, `sfx_served` vang lên. |
| **2:00 – 3:15** | Nhấn **`F8`** (lắc biển/đèn + ném rác) → Nhấn **`F5`** (bật Mưa) → Nhấn **`F6`** (xoay vòng sự kiện đêm) → Nhấn **`Esc`** chỉnh Slider Audio | Biển `HingeJoint` & đèn `SpringJoint` đung đưa, rác `PM_Debris` nảy trên vỉa hè; mưa + tia nước Sub-Emitter + hơi vỉ nướng; 3 thanh trượt dB Audio Mixer. |
| **3:15 – 4:15** | Nhấn **`F7`** bật nhãn AI → Đi gần chó/mèo/gà để kích hoạt `Investigate` / `Flee` → Nhìn xe máy chạy ngang qua | AI chuyển trạng thái real-time trên đầu (`Idle → Wander → Investigate → Flee → Rest`), vệt đèn hậu `TrailRenderer` của xe máy. |
| **4:15 – 5:00** | Nhấn **`F9`** mở Tổng kết ngày → Tiếp tục vào Nhà cung cấp → Kéo thẻ vào Giỏ mua (hợp lệ xanh / lỗi đỏ bay về) | UI Toolkit Drag-and-Drop (`CapturePointer` + ghost `pickingMode=Ignore` + USS transition bay về khi thả ngoài/thiếu tiền). |

### 3.2. Bảng phím tắt khi chơi & Phím Demo bảo vệ (Cheat Sheet)

#### A. Phím điều khiển gameplay (đã xác minh trong `PlayerInputReader.cs`, `InteractionPromptView.cs`, `StoryBook.cs`)
| Phím | Chức năng |
|---|---|
| `W / A / S / D` | Di chuyển nhân vật (`FirstPersonController` dùng `CharacterController`) |
| `Chuột` | Xoay góc nhìn (điều chỉnh độ nhạy bằng `LookScale` trong `PauseMenu`) |
| `E` hoặc `Chuột trái` | Tương tác quầy pha chế, lấy túi trà, nhận/giao đơn ở bàn & xe máy |
| `F` hoặc `Chuột phải` | Thao tác trực tiếp vật đang cầm (mở túi trà, giữ lắc ly trà) |
| `R` | Thực hiện / giữ bước tiếp theo ở trạm Bánh lăn Elmich (đong, đổ, lật, cắt, sốt, cuộn, gói) |
| `V` | Chuyển đổi góc nhìn thứ nhất / góc nhìn thứ ba |
| `B` | Mua gấp 5 đơn vị nguyên liệu ở tiệm góc phố (giá gấp đôi, hồi 30 giây) |
| `H` | Mở lại Sổ tay Cốt truyện & Hướng dẫn (`StoryIntroPanel`) |
| `F1` | Bật / tắt bảng Ghi công (`CreditsText`) |
| `Esc` | Mở / đóng Menu Tạm dừng (`PauseMenu`) & mở khóa con trỏ chuột |

#### B. Phím Demo bảo vệ trước hội đồng (Cheat Sheet)
| Phím Demo | Chức năng tức thì trên màn hình | Hệ thống minh họa |
|---|---|---|
| **`F5`** | Bật / tắt **Mưa VFX** (`Rain` + Sub-Emitter `Splash`) | Bài 7 (Particle System, Collision Planes, Sub-Emitter) |
| **`F6`** | Chuyển nhanh **6 sự kiện đêm** (`Clear → Rain → HotNight → PowerCut → Festival → Inspector`) | Hệ thống `NightPlan` + ánh sáng / thời tiết |
| **`F7`** | Bật / tắt **nhãn trạng thái AI** trên đầu chó, mèo, gà, bồ câu | Bài 8 (FSM 6 trạng thái, VisionCone, LOD) |
| **`F8`** | Kích hoạt **lắc HingeJoint / SpringJoint** trên mái quầy + **ném rác vật lý** nảy trên vỉa hè | Bài 4 & 6 (`PM_Debris`, `HingeJoint`, `SpringJoint`) |
| **`F9`** | Nhảy thẳng sang **Tổng kết ngày → Màn hình Nhà cung cấp Kéo-Thả** | Bài 5 (`DragCardManipulator`, `SupplierPanel`) |

> **Mẹo dự phòng khi demo:** Nếu cần chỉnh sâu hơn trước mặt thầy cô, có thể chọn GameObject trực tiếp trong Hierarchy ở Play Mode:
> - Chọn `NightEffects` → bấm chuột phải component `NightEffectsController` chọn **`Demo: rain on`** / **`Demo: rain off`** hoặc chỉnh `Wind`, `Steam Enabled`.
> - Chọn một con vật → bật `Gizmos` trong Scene View để thấy hình nón nhìn (vàng), bán kính nghe (xanh lam), bán kính sợ (đỏ) và đường đi A* (xanh lá).

---

## Phần 4: Bảng ánh xạ Tiêu chí Môn học (Bài 3 → Bài 8) → Mã nguồn & Prefab

| Học phần / Bài | Tiêu chí kỹ thuật | File C# / Script / Asset chính trong dự án | Thông số & Điểm kiểm chứng nổi bật |
|---|---|---|---|
| **Bài 3: Địa hình (Terrain)** | Tạo Terrain, Raise/Lower, Smooth, Paint Texture (Terrain Layer), Paint Trees, Paint Details, Terrain Settings & Skybox | `Scripts/Editor/TerrainBuilder.cs`<br>`Scripts/Editor/TerrainBuilderMath.cs`<br>`TD_StreetEnd_West/East.asset`<br>`TL_Terrain_Dirt/Grass/Gravel.terrainlayer`<br>`MAT_Skybox_Night.mat` | 2 Terrain tại $x = \pm 256$ (96×100 m), heightmap `129×129`, `FlatNormalized = 0.5` ($y = 0$), `Draw Instanced = true`, `Pixel Error = 12`, `Detail Distance = 40 m`, tối đa 40 cây `PF_StreetTree`, **27 EditMode tests** (`StreetEndTerrainMathTests.cs`). |
| **Bài 4: Tương tác & Vật lý cơ bản** | `CharacterController`, `Rigidbody` (Dynamic/Kinematic), `Collider` (Box/Sphere), `OnCollisionEnter`, `OnTriggerEnter`, `Raycast` | `Scripts/Interaction/Player/FirstPersonController.cs`<br>`Scripts/Interaction/PlayerInteractor.cs`<br>`Scripts/Props/Runtime/DiscardedPropSpawner.cs`<br>`Scripts/Props/Runtime/DiscardedProp.cs`<br>`Scripts/Props/Runtime/PuddleSplashTrigger.cs` | Người chơi dùng `CharacterController` (layer `Player`); rác dùng `BoxCollider` + `Rigidbody` (`Mass = 0.15`, `ContinuousDynamic`, `Interpolate`, `ExcludeLayers`); vũng nước `PF_Physics_PuddleTrigger_*` dùng **Kinematic Rigidbody** + `Is Trigger` (layer `Ignore Raycast`). |
| **Bài 5: UI Nâng cao** | Slider, Toggle, Dropdown, ScrollView, `PlayerPrefs`, **Drag & Drop** | `Scripts/UI/Menu/PauseMenu.cs`<br>`Scripts/Core/GameSettings.cs`<br>`Scripts/Core/PlayerPrefsSettingsStore.cs`<br>`Scripts/UI/Menu/DragCardManipulator.cs`<br>`Scripts/UI/Menu/DragSession.cs`<br>`Scripts/UI/Menu/DragRules.cs`<br>`Scripts/UI/Menu/SupplierPanel.cs`<br>`Scripts/UI/Menu/StoryIntroPanel.cs` | 6 khóa `PlayerPrefs` (`settings.*`) + `TramChanh_IntroSeen`; UI Toolkit `PointerManipulator` + `CapturePointer`, ngưỡng kéo **6 px**, ghost `pickingMode = Ignore`, hit-test `worldBound.Contains`, USS transition `0.15 s` bay về khi hủy; test `DragDropTests.cs`. |
| **Bài 6: Physics nâng cao & Audio** | `PhysicsMaterial` (Friction/Bounce Combine), `HingeJoint`, `SpringJoint`, **Audio Mixer**, nhóm bus, tham số dB | `Art/PhysicsMaterials/PM_Debris.physicMaterial`<br>`PF_Physics_HangingSign_Hinge`<br>`PF_Physics_HangingBulb_Spring`<br>`Scripts/Props/Runtime/HangingSwayDriver.cs`<br>`Resources/Audio/AM_TramChanh.mixer`<br>`Scripts/Audio/AudioDecibel.cs`<br>`Scripts/Audio/AudioManager.cs` | `PM_Debris` (`Bounciness = 0.35`, `BounceCombine = Maximum`); `HingeJoint` giới hạn $\pm 30^\circ$; `SpringJoint` (`Spring = 40`, `Damper = 4`, `Min/Max = 0.5`); `AM_TramChanh` có 3 nhóm (`Master/Sfx/Ambient`), 3 tham số lộ ra quy đổi qua `20 * log10(v)` (chặn `-80 dB`), pool **8 `AudioSource`**, 13 file `.wav` (`amb_street_night` + 12 `sfx_*`). |
| **Bài 7: Particle System & Renderer** | `ParticleSystem` (Duration, Rate, Bursts, Shape, Color/Size/Force over Lifetime, Collision, Sub-Emitter), `TrailRenderer`, `LineRenderer` | `Scripts/Editor/EffectsBuilder.cs`<br>`Scripts/Effects/NightEffectsController.cs`<br>`Scripts/Effects/GrillSteamTracker.cs`<br>`Scripts/Effects/TaillightTrail.cs`<br>`Scripts/Effects/CatenaryCurve.cs`<br>`PF_NightEffects`, `PF_FX_Steam_Grill/Cup`, `PF_FX_Taillight`, `PF_FX_PowerCord` | Mưa: Rate `700/s`, Max `600`, `Stretched Billboard`, `SimulationSpace = World`, **Collision Planes**, **Sub-Emitter** `Splash` (`0.15`); Hơi vỉ nướng: `Emit(14)` khi lật bánh, `Emit(6)` khi chín; Trail: `0.5 s`, reset nếu nhảy $> 3\text{ m}$; Line: phương trình Catenary 24 đoạn. |
| **Bài 8: Cơ chế AI trong Unity 3D** | Cảm nhận (Vision/Hearing/Smell), **FSM**, Pathfinding (**A***), Steering, **AI LOD** | `Scripts/People/AnimalPerception.cs`<br>`Scripts/People/VisionCone.cs`<br>`Scripts/Core/Bootstrap/People/PhysicsLineOfSight.cs`<br>`Scripts/People/AnimalBrain.cs`<br>`Scripts/People/AnimalRoute.cs`<br>`Scripts/People/SeparationSteering.cs`<br>`Scripts/People/AnimalLod.cs`<br>`Scripts/Core/Bootstrap/StreetAnimalWander.cs` | FSM 6 trạng thái (`Idle/Wander/Investigate/Beg/Flee/Rest`), `Flee` ưu tiên cao nhất; `RaycastNonAlloc` không rác bộ nhớ; A* trên `WaypointGraph` (`MinHeap`) + `SeparationSteering` bán kính `0.8 m`; 4 tầng LOD (`≤12 m`, `≤30 m`, `≤60 m`, `>60 m`). |
| **Điểm cộng Nâng cao** | URP, PBR, SSAO, 2-Bone IK, Skinning/Bindpose, Kiến trúc & Test | `Scripts/Editor/ProjectSetup/TramChanhProjectSetup.cs`<br>`Scripts/Editor/VisualPolishUpgrader.cs`<br>`Scripts/Editor/PeoplePostureAuthor.cs`<br>`Scripts/UI/Menu/UiStyle.cs` | MSAA 4x + SSAO + Soft Shadows; **68°** crease smoothing; **128 PBR materials**; sửa bindpose/weight trên **18 mesh**; 2-Bone IK đạt walk drift **2.1 mm**, góc gối **88.0°**; UI Smoked Night-Glass; **1.056 EditMode + 7 PlayMode tests**. |

---

## Phần 5: 16 Câu hỏi Vấn đáp hay gặp nhất & Cách trả lời chuẩn xác

### Câu 1: Vì sao trong Audio Mixer phải dùng công thức decibel `20 * log10(v)` thay vì gán thẳng giá trị Slider `0..1`?
- **Trả lời chuẩn:** Tai người cảm nhận độ lớn âm thanh theo **thang logarit**, không phải tuyến tính, và `AudioMixer` của Unity nhận giá trị fader theo đơn vị **dB** (từ `-80 dB` đến `+20 dB`, với `0 dB` là âm lượng gốc). Nếu gán thẳng `0..1`, phần lớn thay đổi nghe được sẽ bị dồn vào đoạn cuối hoặc không tương xứng với độ kéo thanh trượt. Khi dùng công thức `20 * Mathf.Log10(v)` trong `AudioDecibel.LinearToDb`, kéo thanh trượt về `0.5` tương ứng khoảng `-6 dB`, `0.1` là `-20 dB`, `0.01` là `-40 dB`, giúp cảm giác tăng/giảm âm lượng đều tay và đúng âm học.

### Câu 2: Tại sao khi Slider bằng `0`, hàm `AudioDecibel.LinearToDb` trả về `-80 dB` thay vì tính `log10(0)`?
- **Trả lời chuẩn:** Vì $\log_{10}(0) = -\infty$, nếu truyền `-Infinity` hoặc `NaN` vào `AudioMixer.SetFloat` sẽ gây lỗi hoặc không hợp lệ. Ngoài ra, dải đáy fader của Unity Audio Mixer là **`-80 dB`** (`AudioDecibel.SilenceDb = -80f`, tương đương im lặng hoàn toàn). Do đó `LinearToDb` kiểm tra `if (float.IsNaN(linear) || linear <= 0f) return -80f;`, và kẹp mọi giá trị nhỏ hơn `-80 dB` về `-80 dB`.

### Câu 3: Vì sao vũng nước (`PuddleSplashTrigger`) là Trigger nhưng lại phải gắn thêm **Kinematic Rigidbody**?
- **Trả lời chuẩn:** Theo bảng ma trận va chạm của Unity (*Interaction between collider types*), một Trigger tĩnh (không có Rigidbody) **chỉ** bắn `OnTriggerEnter` khi va chạm với đối tượng có Rigidbody dynamic hoặc kinematic. Trong game, người chơi dùng `CharacterController` chứ **không** gắn `Rigidbody`. Để chắc chắn `OnTriggerEnter/Stay/Exit` luôn kích hoạt với cả `CharacterController`, `NPC` và `Vehicle`, nhóm đặt **Rigidbody ở chế độ `isKinematic = true`** lên chính prefab trigger vũng nước (`PF_Physics_PuddleTrigger_Oval/Irregular`). Khi đó nó trở thành *kinematic trigger collider* và phát sự kiện với mọi loại collider mà không cần sửa prefab người chơi.

### Câu 4: Phân biệt `OnCollisionEnter` và `OnTriggerEnter`. Trong game dùng mỗi loại ở đâu?
- **Trả lời chuẩn:**
  - **`OnCollisionEnter` (`Is Trigger` tắt):** Hai vật cản nhau vật lý, có phản lực, ma sát, độ nảy và trả về struct `Collision` (điểm chạm, `relativeVelocity`). Game dùng trong **`DiscardedProp.cs`** để tính cường độ va chạm của rác rơi xuống vỉa hè (`ImpactCuePolicy`, ngưỡng tốc độ $\ge 0.6\text{ m/s}$, cooldown `0.08 s`) và phát `PropCueRaised`.
  - **`OnTriggerEnter` (`Is Trigger` bật):** Không cản chuyển động (vật đi xuyên qua), chỉ dùng làm vùng cảm biến và nhận tham số `Collider other`. Game dùng ở **`PuddleSplashTrigger.cs`** (bắn nước khi tốc độ ngang $\ge 0.5\text{ m/s}$) và **`HangingNudgeZone.cs`** (SphereCollider bao quanh bảng hiệu/bóng đèn treo để tạo xung lực đẩy nhẹ khi người chơi đi sát).

### Câu 5: Vì sao `PhysicsMaterial` của rác (`PM_Debris`) phải đặt **`Bounce Combine = Maximum`**?
- **Trả lời chuẩn:** Mặt đường và vỉa hè dùng Physics Material mặc định của Unity có `Bounciness = 0` và `Bounce Combine = Average`. Nếu rác (`Bounciness = 0.35`) cũng để `Average`, độ nảy kết hợp sẽ là $(0.35 + 0)/2 = 0.175$ — rác gần như xẹp xuống không nảy. Theo thứ tự ưu tiên Combine của Unity (`Average < Minimum < Multiply < Maximum`), khi đặt **`PM_Debris.bounceCombine = Maximum`**, `Maximum` thắng `Average` của mặt đất nên độ nảy thực tế là $\max(0.35, 0) = 0.35$. Nhờ vậy rác nảy tự nhiên mà không cần chỉnh sửa material của toàn bộ mặt phố.

### Câu 6: Cơ chế Kéo-Thả trong **UI Toolkit** (`DragCardManipulator`) khác gì so với **uGUI** (`IBeginDragHandler`, `IDropHandler`) trên bài giảng?
- **Trả lời chuẩn:** Trong uGUI, `EventSystem` tự động raycast và gọi các interface `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler` trên thẻ và `IDropHandler` trên ô nhận. Còn màn hình Nhà cung cấp của game làm bằng **UI Toolkit**, vốn **không có** các interface này. Thay vào đó, `DragCardManipulator` kế thừa `PointerManipulator` gắn vào thẻ bằng `AddManipulator`:
  - `PointerDownEvent` + `CapturePointer` + kiểm tra dịch chuyển $\ge 6\text{ px}$ thay cho `OnBeginDrag`.
  - `PointerMoveEvent` (khi `HasPointerCapture`) thay cho `OnDrag`.
  - `PointerUpEvent` + `ReleasePointer` thay cho `OnEndDrag`.
  - Lúc thả, không có `IDropHandler` nên `SupplierPanel.ZoneAt` tự kiểm tra `worldBound.Contains(evt.position)` trên ô "Giỏ mua" để xác định thả trúng hay hụt.

### Câu 7: Trong Kéo-Thả UI Toolkit, vì sao phải gọi `CapturePointer`, đặt `pickingMode = Ignore` cho ghost, và dùng ngưỡng 6 px?
- **Trả lời chuẩn:**
  1. **`CapturePointer(evt.pointerId)`:** Ép UI Toolkit gửi mọi `PointerMoveEvent` và `PointerUpEvent` tiếp theo về chính thẻ đang kéo, ngay cả khi con trỏ chuột trượt ra ngoài biên thẻ khi kéo nhanh. Nếu không capture, kéo nhanh sẽ bị đứt sự kiện.
  2. **`ghost.pickingMode = PickingMode.Ignore`:** Nhãn ghost nổi (`Position.Absolute`) nằm ở lớp trên cùng ngay dưới con trỏ chuột; nếu không đặt `Ignore`, ghost sẽ nuốt mất sự kiện chuột/hit-test khiến không nhận diện được ô bên dưới.
  3. **Ngưỡng `StartDistance = 6f` (6 px):** Trong `DragSession.Move`, con trỏ phải đi quá 6 px mới chuyển từ `Pressed` sang `Dragging`. Điều này giúp phân biệt cú **nhấp chuột nhẹ** với thao tác **kéo**, tránh việc lỡ click nhầm làm mua hàng ngoài ý muốn.

### Câu 8: Vì sao nhóm chọn **A* trên `WaypointGraph` + `SeparationSteering`** cho AI động vật phố thay vì dùng `NavMeshAgent`?
- **Trả lời chuẩn:** Có 4 lý do kỹ thuật trực tiếp của dự án:
  1. Con phố 500 m và các điểm neo `WP_*` được **dựng động lúc chạy (runtime)** từ prefab phố, trong khi `NavMeshAgent` cần bake sẵn hoặc bake lại `NavMeshSurface` tốn chi phí.
  2. Dự án đã có sẵn `WaypointGraph` và `PathFollower` cho người đi bộ/xe cộ, tái sử dụng giúp đồng bộ và không phải cài thêm package AI Navigation.
  3. Logic `AnimalBrain`, `AnimalPerception`, `AnimalRoute` hoàn toàn bằng **Pure C#** và có tính tất định (deterministic theo seed), viết được hàng loạt NUnit EditMode test mà không cần mở Scene hay NavMesh thật.
  4. Quanh quầy ở phạm vi ngắn ($< 3\text{ m}$), `AnimalRoute` đi thẳng kết hợp `SeparationSteering` (bán kính tách `0.8 m`, độ lệch tối đa `0.6 m`) và feeler raycast tránh tường, đủ mượt và rất nhẹ CPU.

### Câu 9: Vì sao cả AI động vật (`Animal*Tests`) và Kéo-Thả (`DragDropTests`) đều test được bằng EditMode NUnit mà không cần bấm Play?
- **Trả lời chuẩn:** Vì nhóm tuân thủ kiến trúc tách **Pure C# Domain** khỏi Unity runtime:
  - AI tách cảm nhận qua interface `IAnimalPerception`, `ILineOfSight`, `IAnimalFoodSource` nên EditMode test chỉ cần truyền `ScriptedPerception` và `ManualClock` để kiểm tra đủ 6 trạng thái FSM, cooldown và A* route trong vài mili-giây.
  - Kéo-Thả tách `DragSession` (máy trạng thái nhấn/di chuyển/thả) và `DragRules` (đánh giá hợp lệ + gọi thẳng `Supplier.TryBuyPack` / `UpgradeBook.TryBuy` ở Core) khỏi `DragCardManipulator` và `SupplierPanel`, đảm bảo test EditMode chạy thẳng luật mua thật và không bao giờ lệch với nút "Mua" truyền thống.

### Câu 10: Giải thích thuật toán **2-Bone IK** và **nguyên nhân gốc gây gãy khuỷu tay / lệch bindpose** đã xử lý trên 18 mesh nhân vật?
- **Trả lời chuẩn:**
  - **Nguyên nhân gốc gây gãy khuỷu/hỏng bàn tay trước đây:** Trong `PeoplePostureAuthor.RepairCharacterRigsAndMeshes`, nhóm phát hiện 3 lỗi liên hoàn: (1) vị trí `localPosition` xương vai/khuỷu/tay giữa các prefab `PF_Person_01..06` không khớp tâm ống tay thật của mesh; (2) nhóm `M_Person_03 / 05` có đỉnh bàn tay bị gán nhầm vào `UpperArm` (bone 14/18), còn toàn bộ 18 mesh (`M_Person_01..06_LOD0..2`) chuyển trọng số `0/1` quá gắt tại khuỷu tay nên gập là gãy/xé mesh; (3) ma trận `mesh.bindposes` cũ không khớp với skeleton mới.
  - **Cách sửa triệt để:** Căn lại vị trí nghỉ của xương trên toàn bộ prefab, gán lại trọng số bàn tay và rải dải trọng số `SmoothStep` 2 xương ở vùng khuỷu trên cả **18 mesh**, sau đó reset xương về identity và tính lại `mesh.bindposes[b] = bones[b].worldToLocalMatrix * smr.transform.localToWorldMatrix`.
  - **2-Bone IK giải tích:** Dùng định lý cosin (`SolveArmIK`, `SolveWalkLeg`, `SolveLegIKWorld`) từ độ dài xương trên/dưới (`l1`, `l2`) và khoảng cách tới mục tiêu `d` để tính góc gập gối/khuỷu và góc nâng đùi/vai kết hợp vector cực (`elbowPole`) và hệ trực chuẩn định hướng lòng bàn tay/bàn chân. Nhờ đó `AN_Person_Sit_Idle` đạt góc gối **88.0°**, `AN_Person_Walk` có độ trượt chân Test03 chỉ **2.1 mm** ($\le 10.0\text{ mm}$).

### Câu 11: Cơ chế **AudioSource Pool 8 voice** (`AudioManager`) và **DebrisBudget tối đa 8 rác** (`DiscardedPropSpawner`) giải quyết vấn đề gì?
- **Trả lời chuẩn:** Cả hai đều áp dụng mô hình **Object Pooling / Bounded Budget** để chống giật lag và tràn bộ nhớ khi người chơi hoặc sự kiện spam liên tục:
  - **`AudioManager` (8 voice pool):** Không gọi `Instantiate`/`AddComponent<AudioSource>` lúc chạy; khởi tạo cố định 8 `AudioSource`. Khi có cue mới, `AudioMixModel` kiểm tra **Cooldown** và **Priority** (ví dụ `DayStart/End = 10`, `TicketBell = 9`, `OrderFailed = 8`, `GrillSizzleLoop = 3`). Nếu cả 8 voice đều bận, cue ưu tiên cao sẽ thay thế voice ưu tiên thấp nhất, không bao giờ gây vỡ tiếng hay spike CPU.
  - **`DebrisBudget` (tối đa 8 rác):** Khi bỏ món thứ 9, `DebrisBudget` ép hủy vật cũ nhất ngay lập tức, đồng thời mỗi rác tự thu nhỏ dần trong `1.5 s` cuối và tự hủy sau `6 s`. Rác cũng nằm trên layer `HeldItem` và `ExcludeLayers` với `Player/NPC/Interactable` nên không cản bước đi và không bị raycast tương tác nhầm.

### Câu 12: **AI LOD 4 tầng** (`AnimalLod`) và **Terrain GPU Instancing** tối ưu hiệu năng ra sao?
- **Trả lời chuẩn:**
  - **`AnimalLod` 4 tầng:** Tính khoảng cách từ động vật tới người chơi để giảm tần suất "nghĩ" (cảm nhận + FSM) và "di chuyển": `Near (≤ 12 m)` nghĩ `0.1 s`, đi mỗi frame; `Mid (≤ 30 m)` nghĩ `0.3 s`, đi `0.1 s`; `Far (≤ 60 m)` nghĩ `1 s`, đi `0.4 s`; `Dormant (> 60 m)` nghĩ `2 s`, đi `1 s`. Kết hợp `Physics.RaycastNonAlloc` và danh sách tái sử dụng nên AI ở xa gần như không tốn CPU và 0 byte GC alloc mỗi frame.
  - **Terrain Optimization (`TerrainBuilder.cs`):** Bật **`Draw Instanced`** để GPU vẽ các patch địa hình bằng GPU Instancing (giảm mạnh draw calls), nâng `Pixel Error = 12` (lưới thô hợp lý vì có sương mù Exponential Squared mật độ `0.0055`), giới hạn `Detail Distance = 40 m`, `Detail Density = 0.5`, `Base Map Distance = 80 m`, `Tree Distance = 120 m`, tắt `Cast Shadows` và `enableTreeColliders` vì Terrain nằm ngoài khu vực đi lại ($x = \pm 256$).

### Câu 13: Vì sao đặt `StreetEndTerrains` trong Scene `SCN_TramChanh_Main` mà không đặt trong prefab `PF_TramChanh_StreetExtended`?
- **Trả lời chuẩn:** Có 2 lý do kiến trúc rõ ràng (`COURSE_BAI3_TERRAIN.md` & `TerrainBuilder.cs`):
  1. Prefab `PF_TramChanh_StreetExtended` được sinh lại từ đầu bằng tool `ExtendedStreetBuilder`; nếu nhúng Terrain vào prefab đó thì lần rebuild sau Terrain sẽ bị xóa mất.
  2. Các test cấu trúc phố (`WaypointGraphBuilderTests`, `BuildingFoundationGapTests`) đọc trực tiếp prefab `PF_TramChanh_StreetExtended`. Đặt `StreetEndTerrains` làm root trong Scene giúp tách bạch dữ liệu môi trường ngoại ô, không ảnh hưởng pipeline dựng phố và test tự động.

### Câu 14: So sánh **Hinge Joint**, **Spring Joint** và **Fixed Joint** trong dự án? Vì sao vật treo dùng `ExcludeLayers` và `Ignore Raycast`?
- **Trả lời chuẩn:**
  - **`HingeJoint` (`PF_Physics_HangingSign_Hinge`):** Xoay quanh 1 trục cố định `(0, 0, 1)`, có giới hạn góc `-30°..+30°` và `Limit Bounciness = 0.1`, phù hợp cho biển treo móc đung đưa một chiều.
  - **`SpringJoint` (`PF_Physics_HangingBulb_Spring`):** Nối đàn hồi theo khoảng cách tự nhiên `0.5 m` với độ cứng `Spring = 40 N/m` và giảm chấn `Damper = 4`, phù hợp cho bóng đèn dây thả dập dềnh theo 3 chiều.
  - **`FixedJoint`:** Khóa cứng hai Rigidbody như hàn dính (không dùng trong game).
  - **Layer & Collision:** Vùng cảm biến `NudgeZone` dùng `Ignore Raycast` để tia `PlayerInteractor` (dùng `QueryTriggerInteraction.Collide`) không bắt nhầm thành vật tương tác; còn collider rắn của vật treo loại trừ `Player/NPC/Interactable/HeldItem` để không cản đường nhân vật đi bộ hay đẩy đồ trên quầy.

### Câu 15: Hệ thống hạt Mưa (`PF_NightEffects`) được thiết kế thế nào để vừa đẹp vừa nhẹ?
- **Trả lời chuẩn:**
  1. Chỉ dựng một hộp `Box (20 × 20 × 0.5)` đặt cao `+8 m` phía trên đầu người chơi (theo `LateUpdate`) thay vì rải hạt khắp con phố 500 m, dùng **`Simulation Space = World`** để giọt đang rơi không bị dính theo bước chạy của người chơi.
  2. Dùng **`Stretched Billboard`** (`lengthScale = 8`) kết hợp `Force over Lifetime` gió ngang `4..8 m/s²` để tạo vệt mưa xiên tự nhiên, giới hạn cứng `Max Particles = 600`.
  3. Dùng **Collision `Planes`** (1 mặt phẳng tại mặt đất) thay cho World Collider để hạt chết ngay khi chạm sàn (`Lifetime Loss = 1`) với chi phí rất thấp, và kích hoạt **Sub-Emitter** `Splash` chỉ với xác suất **0.15** (15% giọt tạo tia nước). Khi tắt mưa, code hạ cường độ mượt về 0 trong 3 giây rồi đợi `particleCount == 0` mới `Stop()`, không tắt đột ngột GameObject.

### Câu 16: Tại sao tách Pure C# Domain, dùng `IEventBus` (`readonly struct`), và vì sao `PlayerPrefsSettingsStore` lưu cả Toggle/Quality bằng `float`?
- **Trả lời chuẩn:**
  - Tách Pure C# Domain + `IEventBus` (`readonly struct`) giúp không tạo rác bộ nhớ (zero boxing/GC alloc khi bắn sự kiện), các module `Orders`, `Drinks`, `Cakes`, `Audio`, `Effects`, `UI` hoàn toàn không tham chiếu chéo `MonoBehaviour` của nhau, dễ bảo trì và chạy được hơn 1.000 EditMode test không cần Scene.
  - `ISettingsStore` dùng một giao diện thống nhất `TryGetFloat/SetFloat` (mỗi lần đổi gọi `PlayerPrefs.SetFloat` + `PlayerPrefs.Save`) để giữ tương thích ngược 100% với các store lưu trữ và test cũ: nên `ShowKeyHints` (Toggle) lưu `0/1` (`settings.show_key_hints_flag`) và `QualityLevel` lưu chỉ số nguyên dạng float (`settings.quality_level_index`), còn chuỗi JSON phím điều khiển (`Rebind`) lưu riêng bằng `PlayerPrefs.SetString` trong `PlayerPrefsRebindTextStore`.

---

## Phần 6: Thông số Hiệu năng thực tế (Unity Profiler & Automated Tests)

| Hạng mục đo đạc (Unity 6 `6000.6.0f1` — Play Mode `SCN_TramChanh_Main`) | Giá trị đo thực tế | Ghi chú kỹ thuật |
|---|---|---|
| **Draw Calls / Batches (`UnityStats.drawCalls`)** | `464` | Bao gồm cả phố đêm 500 m, quầy, bàn khách, nhân vật, đèn mềm & mưa |
| **SetPass Calls (`UnityStats.setPassCalls`)** | `42` | URP SRP Batcher gộp shader hiệu quả |
| **Triangles / Vertices (`UnityStats`)** | `217.458 tris` / `265.427 verts` | Trong ngân sách tối ưu cho cảnh phố đêm 3D URP |
| **Audio Mixer & Âm thanh Runtime** | `AudioManager.UsesMixer = True`, `13/13` AudioClips (`Resources.Load`) | `amb_street_night` phát lặp trực tiếp qua nhóm `Ambient`, `sfx_day_start` qua `Sfx` |
| **Particle System (`NightEffectsController`)** | Mưa `211` hạt đang rơi (`emRate = 420.0`, `Max Particles = 600`), Tia nước `35` hạt | Đạt trần dưới 600 hạt |
| **Automated Tests — EditMode** | **`1.056 / 1.056 Passed`** (`0 failed`, `0 skipped`, `34.20s`) | Chạy trực tiếp qua Unity Test Runner |
| **Automated Tests — `PeopleCharacterPlayModeTests`** | **`7 / 7 Passed`** (`0 failed`, `0 skipped`, `3.92s`) | Độ trượt chân đi bộ `L=2.0mm, R=2.0mm`; góc gối ngồi `88.0 deg`, `Hips Y=0.300m` |
| **Art Contract Audit (`art_contract_audit.py`)** | **`339 checks ok, 0 FAIL`** -> **PASS** | `38 WARN` là cảnh báo quy ước đã biết từ nền cũ |

### Hướng dẫn đọc nhanh bảng số liệu khi hội đồng kiểm tra trực tiếp
- **Mở Game View → `Stats` (hoặc `Window > Analysis > Profiler`):**
  - **FPS / Frame Time:** Cho thấy mức khung hình ổn định dù phố dài 500 m, có đèn mềm (`Soft Shadows`), `SSAO`, `RP_Stall`, hiệu ứng hạt mưa/hơi nước và hàng chục người/động vật phố nhờ **AI LOD 4 tầng**, **Terrain GPU Instancing** (`Draw Instanced`), **Collision Planes** và **Audio/Debris Pool 8 phần tử**.
  - **Batches / SetPass Calls:** Thấp và ổn định nhờ URP **SRP Batcher**, tắt `Cast Shadows` cho Terrain/hạt/trail/rác, và `Detail Distance = 40 m`.
  - **Test Runner (`Window > General > Test Runner`):** Tất cả **EditMode tests** (Domain, Ground Truth `GT-001`…`GT-008`, Terrain Math, Drag-Drop, Audio dB, Props Logic, AI Brain/Perception/Route) và **PlayMode tests** (Bootstrap + End-to-End Slice) đều **PASS 100%**.

---

## Phần 7: Checklist chuẩn bị trước giờ báo cáo & Danh sách ảnh Before/After

### 7.1. Checklist 10 bước trước khi bước lên bục bảo vệ
- [ ] Mở đúng workspace & scene **`Assets/TramChanh/Scenes/Gameplay/SCN_TramChanh_Main.unity`** trong Unity 6.
- [ ] Kiểm tra các asset Editor đã được tạo sẵn trên đĩa:
  - `Assets/TramChanh/Resources/Audio/AM_TramChanh.mixer` (3 nhóm `Master/Sfx/Ambient`, 3 tham số lộ ra).
  - `StreetEndTerrains` (`TD_StreetEnd_West.asset`, `TD_StreetEnd_East.asset`) ở hai đầu phố.
  - `Assets/TramChanh/Art/PhysicsMaterials/PM_Debris.physicMaterial` và các prefab `PF_Physics_*`, `PF_NightEffects`, `PF_FX_*`.
- [ ] Nếu muốn trình diễn **Sổ tay Cốt truyện tự động mở lần đầu**, vào menu **`Edit > Clear All PlayerPrefs`** trước khi bấm Play (hoặc giữ nguyên rồi nhấn **`H`** khi demo).
- [ ] Bấm **Play**, kiểm tra nhanh từng phím Demo **`F5`**, **`F6`**, **`F7`**, **`F8`**, **`F9`** và phím chơi **`WASD`**, **`E`**, **`F`**, **`R`**, **`V`**, **`B`**, **`H`**, **`F1`**, **`Esc`** hoạt động trơn tru.
- [ ] Mở sẵn cửa sổ **Test Runner** (hoặc ảnh chụp kết quả xanh toàn bộ EditMode + PlayMode) và **Game View > Stats** / **Profiler** để sẵn sàng trình chiếu khi được hỏi về hiệu năng.
- [ ] Chuẩn bị sẵn thư mục ảnh **Before / After** ở mục 7.2 trong slide hoặc trình xem ảnh để Thành viên 2 chiếu đối chiếu trực tiếp.
- [ ] Chỉnh độ phân giải Game View **1920×1080** (hoặc `16:9`), tắt Maximize on Play nếu cần mở song song `Audio Mixer` / `Stats` / `Scene Gizmos` khi trả lời vấn đáp.
- [ ] Phân công rõ **1 người điều khiển máy cố định** suốt 5 phút Demo để 4 thành viên còn lại chỉ tay và nói trôi chảy, không mất thời gian đổi chỗ.

### 7.2. Danh sách ảnh Before / After chứng minh chất lượng kỹ thuật (đã xác thực)

| Hạng mục đối chiếu | Ảnh **BEFORE** (Trước khi sửa) | Ảnh **AFTER** (Sau khi nâng cấp 2-Bone IK / Bindpose / PBR / UI) |
|---|---|---|
| **Tư thế ngồi bàn két nhựa & bàn chân chạm đất (`88.0°`)** | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/04_Sit_Side34.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/05_Sit_Front34.png` | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_After/04_Sit_Side34.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/01a_Sit_PF02_Table.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/01b_Sit_PF03_PF04_PF05.png` |
| **Động tác uống trà / ăn bánh (`AN_Person_Eat_Drink_Loop`)** | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/06_Eat_34.png` | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_After/06_Eat_Reach.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_After/06b_Eat_Sip.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/01c_Sit_Friend01_Eat.png` |
| **Tư thế lái xe máy (`PF_Rider_01` & `PF_Rider_02`)** | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/07_Rider01_Side.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/08_Rider01_34.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/09_Rider02_Side.png` | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/02a_Rider01_Side_34.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/02b_Rider02_Side_34.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_After/07_Rider01_Side.png` |
| **Đi bộ (`AN_Person_Walk`, drift `2.1 mm`)** | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_Before/03_Walk_Side.png` | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/Postures_After/03_Walk_Contact.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/02c_Walk_Idle_PF02.png` |
| **Ánh sáng, Vũng nước PBR, UI Smoked Night-Glass & Gameplay thực tế** | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/05_TitleScreen_3DBackdrop.png` | `/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/03_Stall_NoFloatingProps.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/04_Puddles_NightWater.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/05a_TitleScreen_ProUI.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/05b_Gameplay_HUD_ProUI.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/VisualOverhaul/06_PlayMode_LiveCustomer_And_Rider.png`<br>`/Users/nthtam/.gemini/antigravity/brain/7ea37817-86db-4ce9-8ff5-37bad71fb2d1/Screenshots/StoryTutorial/01_TitleScreen_WithGuide.png` |
