using System.Collections.Generic;
using TramChanh.Core;

namespace TramChanh.UI.Menu
{
    /// <summary>
    /// Story and starting gameplay guide for Trạm Chanh. Pure C#, using only confirmed menu,
    /// controls, events and upgrades from the project.
    /// </summary>
    public static class StoryBook
    {
        public const string SeenKey = "TramChanh_IntroSeen";

        private static readonly StoryPage[] DefaultPages =
        {
            new StoryPage(
                "CHƯƠNG I · CỐT TRUYỆN",
                "Ánh Đèn 18 Giờ Trên Con Phố 500 Mét",
                "Khởi đầu mới của chiếc xe đẩy Trạm Chanh",
                "Khi ánh nắng chiều tắt dần sau những dãy phố, cả con đường dài 500 m mới thực sự thức giấc. "
                + "Đúng 18:00, bóng đèn dây vàng bật sáng bên vỉa hè, mười bộ bàn két nhựa vàng xếp gọn gàng, "
                + "còn chú mèo, con gà và chú chó phố ngoài hiên tây lại lững thững bắt đầu ca trực đêm cùng quán.\n\n"
                + "Bạn vừa tiếp quản Trạm Chanh — chiếc xe đẩy mái tôn nhỏ nhắn với giá treo túi trà đỏ, "
                + "vỉ nướng bánh Elmich còn ấm và 1 sao uy tín đầu tiên. Từ 18:00 đến 24:00 mỗi đêm, "
                + "chỉ một mình bạn đứng quầy: đón khách vãng lai, khách quen và cả những cuốc xe máy tấp vội bên lề đường.",
                "«Không có phép màu nào ngoài đôi tay của bạn — mỗi túi trà lắc vừa nhịp, "
                + "mỗi mẻ bánh lăn nướng thơm giòn là một lời hẹn khách quay lại đêm sau.»",
                UiIcons.NameFor(NightEvent.Festival)),

            new StoryPage(
                "CHƯƠNG II · HÀNH TRÌNH 5 SAO",
                "Từ Quầy Nhỏ Đến Biểu Tượng Phố Đêm",
                "Mở vị trà mới · Đón Nhà phê bình · Thuê Nhân viên phụ",
                "Đêm đầu tiên bạn khởi nghiệp với Trà Olong - Chanh tươi (20.000đ) và Bánh lăn nướng Truyền Thống (20.000đ). "
                + "Phục vụ nhanh và chuẩn vị để nâng uy tín lên 5 sao:\n"
                + "• 2 sao: Mở khóa Trà Olong - Chanh dây (30.000đ) và Đèn dây giúp khách chờ lâu hơn.\n"
                + "• 3 sao: Mở khóa vị Xoài, có thể thuê Nhân viên phụ nhận đơn/giao bàn (350.000đ, lương 30.000đ/đêm) "
                + "và bắt đầu đón Nhà phê bình ẩm thực (làm Hoàn hảo & nhanh được thưởng gấp đôi tiền và +25 uy tín).\n"
                + "• 4 sao – 5 sao: Mở khóa vị Đào, Quả mọng, Mãng cầu (30.000đ) cùng Bảng menu vàng.\n\n"
                + "Mỗi đêm đều có bất ngờ riêng: Đêm mưa, Đêm nóng tốn gấp đôi đá, Mất điện 21:00–21:20, "
                + "Hội phố 20:00–21:00 hay Thanh tra vệ sinh ghé chấm điểm!",
                "Mục tiêu mỗi đêm: đạt chỉ tiêu phục vụ trước 24:00, rồi ghé Nhà cung cấp để nhập hàng "
                + "và nâng cấp Thùng đá lớn, Tủ kho, Mối nhập sỉ.",
                UiIcons.StarFull),

            new StoryPage(
                "HƯỚNG DẪN 1/3 · ĐIỀU KHIỂN",
                "Làm Chủ Đôi Tay Sau Quầy",
                "4 bước cho mọi đơn hàng · Phím điều khiển cơ bản",
                "1. NHẬN ĐƠN: Đi tới bàn có khách hoặc xe máy đỗ lề đường, ngắm vào và bấm [E] → chọn Nhập đơn → Gửi tới quầy.\n"
                + "2. CHẾ BIẾN: Pha trà ở giá đỏ & cánh phải quầy, hoặc nướng bánh ở cánh trái quầy.\n"
                + "3. ĐẶT LÊN QUẦY GIAO: Món xong thì ngắm vào Quầy giao ở giữa bàn, bấm [E] đặt xuống.\n"
                + "4. GIAO ĐÚNG KHÁCH: Tay trống bấm [E] ở Quầy giao để bưng đơn, mang tới đúng bàn/xe và bấm [E] giao món. "
                + "(Đơn có cả nước và bánh có thể mang giao từng phần trước!)",
                "WASD: Di chuyển  ·  Chuột: Nhìn quanh  ·  V: Đổi góc nhìn thứ nhất / ba\n"
                + "E / Chuột trái: Tương tác quầy & khách  ·  F / Chuột phải: Dùng món đang cầm\n"
                + "R: Bước làm bánh tiếp theo  ·  B: Mua gấp nguyên liệu  ·  Esc: Tạm dừng  ·  H: Mở lại sổ tay",
                UiIcons.Goal),

            new StoryPage(
                "HƯỚNG DẪN 2/3 · PHA TRÀ & BÁNH",
                "Công Thức Chuẩn Quán Trạm Chanh",
                "Chất lượng Hoàn hảo nhân 1,3 lần tiền · Giao nhanh cộng thêm 15%",
                "PHA TRÀ OLONG (Giá trà đỏ & cánh phải quầy):\n"
                + "Lấy túi trà trên giá đỏ [E] → Mở túi [F] → Thêm thạch dừa [E] → Thêm thạch chanh [E] "
                + "→ Xúc đá [E] → Giữ [F] lắc đều → Lau túi ở khăn [E] → Đặt lên Quầy giao [E].\n\n"
                + "NƯỚNG BÁNH LĂN (Cánh trái quầy — khuôn Elmich):\n"
                + "Đứng cạnh quầy bánh, bấm hoặc giữ phím [R] theo đúng nhịp trên bảng Đang cầm:\n"
                + "Cầm ca đong → Giữ đong bột → Mở khuôn & đổ bột → Đóng nắp nướng → Mở nắp lật bánh "
                + "→ Giữ cắt → Giữ rưới sốt → Giữ cuộn dọc → Gói giấy → Đặt lên Quầy giao [E].",
                "Mẹo nhỏ: Luôn quan sát bảng «Đang cầm» ở góc trên bên phải và thanh tiến trình khi giữ phím — "
                + "nhả đúng ngưỡng để bánh vàng giòn không cháy và đạt hạng Hoàn hảo!",
                UiIcons.NameFor(Ingredient.Ice)),

            new StoryPage(
                "HƯỚNG DẪN 3/3 · MẸO SINH TỒN",
                "Bí Kíp Chạy Quán Đêm Không Hụt Nhịp",
                "Thanh kiên nhẫn · Chuỗi phục vụ · Kho nguyên liệu",
                "• THANH KIÊN NHẪN: Dưới mỗi thẻ đơn góc trên trái có thanh màu xanh → cam → đỏ. "
                + "Hết thanh khách sẽ bỏ đi! Ngay khi bạn cầm đơn từ Quầy giao đi bưng, khách sẽ ngừng tụt kiên nhẫn.\n"
                + "• CHUỖI PHỤC VỤ (COMBO): Phục vụ liên tiếp các đơn không bị Kém và còn ít nhất 1/3 kiên nhẫn "
                + "để cộng thưởng combo (+5% mỗi nấc, tối đa +25%).\n"
                + "• KHO & TIỆM GÓC PHỐ: Đá tan hết sau mỗi đêm; thiếu đá, thạch, bột hay giấy gói khách sẽ bỏ đi ngay. "
                + "Nếu lỡ hết hàng giữa đêm, bấm [B] mua gấp 5 đơn vị ở tiệm góc phố (giá gấp đôi, hồi 30 giây). "
                + "Hết giờ 24:00, hãy nhập đủ hàng ở Nhà cung cấp trước khi mở ca mới.",
                "Đêm đầu tiên đã sẵn sàng! Thẻ hướng dẫn nhanh ở góc dưới phải sẽ đồng hành cùng bạn trong đơn đầu tiên. "
                + "Bấm [H] bất cứ lúc nào để mở lại sổ tay này.",
                UiIcons.Money)
        };

        public static IReadOnlyList<StoryPage> Pages => DefaultPages;

        public static bool HasSeenIntro(ISettingsStore store)
        {
            return store != null && store.TryGetFloat(SeenKey, out float value) && value >= 0.5f;
        }

        public static void MarkIntroSeen(ISettingsStore store)
        {
            if (store == null) { return; }
            store.SetFloat(SeenKey, 1f);
        }
    }
}
