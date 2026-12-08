# Cốt Truyện & Hướng Dẫn Chơi Khi Bắt Đầu — Trạm Chanh

**Phạm vi:** `game-MP` (`TramChanh.UI`, `TramChanh.App`)  
**Nguyên tắc thương hiệu:** Toàn bộ tên quán (**Trạm Chanh**), giờ mở cửa (**18:00–24:00**), con phố 500 m, thực đơn thật (**Trà Olong - Chanh tươi** 20.000đ, **Bánh lăn nướng Truyền Thống** 20.000đ, các vị trà mở khóa theo sao ở mức 30.000đ: Chanh dây 2★, Xoài 3★, Đào 4★, Quả mọng & Mãng cầu 5★), nâng cấp và sự kiện đêm đều bám sát dữ liệu thực tế của dự án (`GAMEPLAY_DESIGN.md`, `MenuBook.cs`, `UpgradeBook.cs`, `NightPlan.cs`).

---

## Phần 1: Cốt truyện — *"Ánh Đèn 18 Giờ — Câu Chuyện Trạm Chanh"*

### Chương I: Khởi đầu mới trên con phố 500 mét
Mỗi buổi chiều muộn, khi ánh nắng tắt dần sau những dãy nhà phố cổ dài 500 mét, cả vỉa hè mới thực sự thức giấc. Đúng **18:00**, bóng đèn dây vàng bật sáng, mười bộ bàn két nhựa vàng xếp ngay ngắn bên lề đường, và tiếng xe máy bắt đầu lướt qua dưới ánh đèn phố đêm.

Bạn vừa tiếp quản **Trạm Chanh** — chiếc xe đẩy mái tôn nhỏ nhắn gắn biển hiệu quen thuộc ở góc vỉa hè. Trong quầy chẳng có phép màu nào ngoài giá treo túi trà đỏ, vỉ nướng bánh Elmich còn ấm, thùng đá và một số vốn khởi nghiệp vừa đủ cho đêm đầu tiên. Ngoài hiên phía tây vẫn có ba người bạn bốn chân quen mặt — chú mèo, con gà và chú chó phố — lững thững dạo quanh làm bạn cùng tiếng rao đêm.

### Chương II: Hành trình từ 1 sao đến biểu tượng phố đêm (1★ → 5★)
Khách tìm đến Trạm Chanh mỗi người một nhịp sống: nhóm sinh viên ghé uống trà chanh mát lạnh tán gẫu, gia đình gọi cả trà lẫn bánh lăn nóng giòn, dân văn phòng tan ca tấp xe máy bên lề đường vội vã mang đi, và những vị khách quen luôn nhớ đúng hương vị làm nên tên tuổi của quán.

* **1★ Khởi nghiệp:** Phục vụ chu đáo **Trà Olong - Chanh tươi** (20.000đ) và **Bánh lăn nướng Truyền Thống** (20.000đ).
* **2★ Khởi sắc:** Mở khóa **Trà Olong - Chanh dây** (30.000đ) và dây đèn trang trí giúp khách kiên nhẫn hơn.
* **3★ Rẽ sóng:** Mở khóa **Trà Olong - Xoài** (30.000đ), đủ uy tín để thuê **Nhân viên phụ** phụ giúp nhận đơn/giao món và đón **Nhà phê bình ẩm thực** khó tính (phục vụ Hoàn hảo & nhanh sẽ nhận tiền boa gấp đôi và +25 uy tín; ngược lại bị trừ nặng).
* **4★ Vững vàng:** Mở khóa **Trà Olong - Đào** (30.000đ) và **Bảng menu vàng** tăng giá trị mọi đơn hàng.
* **5★ Biểu tượng phố đêm:** Mở khóa **Quả mọng** & **Mãng cầu** (30.000đ), biến góc vỉa hè Trạm Chanh trở thành điểm hẹn ấm áp nhất từ **18:00 đến 24:00**, vượt qua cả những đêm mưa, đêm nóng tốn gấp đôi đá, sự cố mất điện 21:00–21:20, cơn lũ khách Hội phố 20:00–21:00 và các đợt Thanh tra vệ sinh.

---

## Phần 2: Hướng dẫn chơi khi bắt đầu vào game

### 1. Sổ tay mở đầu (`StoryIntroPanel`)
- **Khi nào hiện:** Tự động mở ngay khi người chơi bấm **Chơi** lần đầu tiên trên màn hình tiêu đề (`Day == 1 && TotalServed == 0 && !StoryBook.HasSeenIntro(store)`). Người chơi có thể lật từng trang hoặc bấm **Bỏ qua**.
- **Mở lại mọi lúc:** Qua nút **Cốt truyện & Hướng dẫn** trên Màn hình Tiêu đề / Menu Tạm dừng (`Esc`), hoặc bấm phím **`H`** khi đang đứng bán hàng (khi bấm `H` giữa game sẽ mở thẳng trang Hướng dẫn điều khiển và vẫn cho lùi về đọc lại Cốt truyện).
- **Cấu trúc 5 trang:**
  1. **Chương I · Cốt truyện:** Bối cảnh phố đêm 18:00–24:00 & chiếc xe đẩy Trạm Chanh.
  2. **Chương II · Hành trình 5 sao:** Thực đơn, mở khóa sao, Nhà phê bình, Nhân viên phụ, 6 sự kiện đêm và nâng cấp.
  3. **Hướng dẫn 1/3 · Điều khiển & Nhịp bán hàng:** 4 bước (Nhận đơn → Chế biến → Đặt lên Quầy giao → Giao đúng khách) và bảng phím tắt.
  4. **Hướng dẫn 2/3 · Pha trà & Nướng bánh:** Chuỗi thao tác chuẩn trên giá trà đỏ và khuôn Elmich (`[R]` cho bước bánh).
  5. **Hướng dẫn 3/3 · Giữ khách & Sinh tồn tới 24:00:** Thanh kiên nhẫn, chuỗi phục vụ combo, quản lý kho nguyên liệu, mua gấp phím `[B]` và Nhà cung cấp cuối ngày.

### 2. Thẻ hướng dẫn tương tác đơn hàng đầu tiên (`FirstNightGuideModel` + `FirstNightGuideView`)
- **Khi nào bật:** Khi người chơi chưa hoàn thành đơn đầu tiên (`TotalServed == 0`), có thể tắt/bật cùng mục **Hiện gợi ý phím** trong menu `Esc`.
- **Vị trí:** Thẻ gọn ở góc dưới bên phải màn hình, tự động cập nhật theo đúng trạng thái thực tế của `IOrderService` và `IHeldItemSlot` qua `IEventBus`:
  - `TakeOrder`: Hướng dẫn tới bàn có khách / xe máy bấm `[E]` → Nhập đơn → Gửi tới quầy.
  - `PrepareItem`: Hiện công thức đúng theo loại món trong đơn (Trà Olong bên cánh phải hoặc Bánh lăn `[R]` bên cánh trái, hoặc cả hai).
  - `PlaceOnReady`: Khi tay đang cầm món đã hoàn tất (`IsFinished == true`), nhắc đặt lên Quầy giao `[E]`.
  - `PickUpReady`: Khi đơn đã đủ trên Quầy giao (`OrderStatus.Ready`), nhắc tay trống bấm `[E]` để bưng đơn.
  - `DeliverOrder`: Khi đang bưng đơn (`PickedUpByLobby`), chỉ rõ tên bàn hoặc xe máy cần giao (`Bàn N` / `Xe máy N`).
  - `Completed` → `Hidden`: Chúc mừng hoàn thành đơn đầu tiên và tự ẩn sau 8 giây.
