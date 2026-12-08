#!/usr/bin/env python3
"""Builds the project report (docx) and the presentation (pptx) from the repository.

    python3 Automation/build_baocao.py

Inputs : Docs/BaoCao/hinh/*.png   screenshots (names listed in SLOTS; a missing one falls back or shows a placeholder)
         Docs/BaoCao/so_lieu.json test results and notes typed in by whoever ran Unity (null = "chưa chạy")
Outputs: Docs/BaoCao/BaoCao_TramChanh.docx, Docs/BaoCao/ThuyetTrinh_TramChanh.pptx
Static numbers (scripts, tests, assemblies, lines) are counted from the repo here, never typed by hand.
Needs: pip install python-docx python-pptx pillow
"""
import json, os, re, subprocess, sys, datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HINH = ROOT / "Docs/BaoCao/hinh"
OUT = ROOT / "Docs/BaoCao"

# slot -> (caption, fallback path relative to repo root or None). A fallback is an OLD image and is captioned as such.
SLOTS = {
    "10_quay_nhin_tu_pho.png": ("Quầy Trạm Chanh nhìn từ phía phố", "QA/Screenshots/Capture_20261015_1519/02_Stall_CustomerView.png"),
    "11_mat_quay.png": ("Mặt quầy: bếp nướng, khay thạch, giấy gói", "QA/Screenshots/Capture_20261015_1519/04_Counter_CloseUp.png"),
    "12_hud_dem_choi.png": ("Giao diện trong đêm: thẻ đơn, chấm màu vị, tiền, sao, thanh kiên nhẫn", "QA/Screenshots/MAC019/c1_hud_running.png"),
    "13_nhap_don.png": ("Khung nhập đơn", None),
    "14_nha_cung_cap.png": ("Màn nhà cung cấp: nguyên liệu, nâng cấp, giỏ mua", None),
    "15_tong_ket_ngay.png": ("Tổng kết cuối ngày với số sao", "QA/Screenshots/MAC019/c2_end_of_day.png"),
    "16_khach_ngoi_ghe.png": ("Khách ngồi ghế đẩu ăn uống", None),
    "17_nguoi_lai_xe.png": ("Khách lái xe máy tấp vào mua mang đi", None),
    "18_pho_giua.png": ("Giữa con phố 500 m", None),
    "19_dau_pho.png": ("Đầu phố và địa hình ngoài cổng", "Docs/BaoCao/hinh/02_terrain_dau_pho.png"),
    "20_phuong_tien_mua.png": ("Đêm mưa trên phố", "Docs/BaoCao/hinh/01_quay_mua_vungnuoc_nguoi.png"),
    "21_menu_cai_dat.png": ("Menu tạm dừng và cài đặt", "Docs/BaoCao/hinh/04_menu_cai_dat_moi.png"),
}

def run(cmd):
    try:
        return subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, timeout=120).stdout.strip()
    except Exception:
        return ""

def is_image(p):
    try:
        from PIL import Image
        with Image.open(p) as im:
            im.verify()
        return True
    except Exception:
        return False

def pick_image(slot):
    """Returns (path or None, caption). Old fallbacks are marked in the caption."""
    caption, fallback = SLOTS[slot]
    p = HINH / slot
    if p.exists() and is_image(p):
        return p, caption
    if fallback and (ROOT / fallback).exists() and is_image(ROOT / fallback):
        return ROOT / fallback, caption + " (ảnh cũ, chưa chụp lại)"
    return None, caption + " (chưa có ảnh)"

def count_static():
    def files(base, ext):
        return [p for p in (ROOT / base).rglob("*" + ext)] if (ROOT / base).exists() else []
    scripts = files("Assets/TramChanh/Scripts", ".cs")
    tests = files("Assets/TramChanh/Tests", ".cs")
    lines = 0
    for p in scripts:
        try:
            lines += sum(1 for _ in open(p, encoding="utf-8", errors="ignore"))
        except Exception:
            pass
    tcount = {"EditMode": 0, "PlayMode": 0}
    pat = re.compile(r"^\s*\[(Test|TestCase|UnityTest)\b", re.M)
    for p in tests:
        txt = open(p, encoding="utf-8", errors="ignore").read()
        n = len(pat.findall(txt))
        key = "PlayMode" if "/PlayMode/" in str(p).replace("\\", "/") else "EditMode"
        tcount[key] += n
    return {
        "scripts": len(scripts), "lines": lines, "test_files": len(tests),
        "editmode": tcount["EditMode"], "playmode": tcount["PlayMode"],
        "asmdef": len(files("Assets/TramChanh", ".asmdef")),
        "commits": run(["git", "rev-list", "--count", "HEAD"]) or "?",
        "head": run(["git", "rev-parse", "--short", "HEAD"]) or "?",
    }

def load_data():
    p = OUT / "so_lieu.json"
    d = json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}
    d.setdefault("ngay_cap_nhat", datetime.date.today().isoformat())
    d.setdefault("nhom", "Nhóm [điền tên nhóm]")
    d.setdefault("thanh_vien", ["[Thành viên 1]", "[Thành viên 2]", "[Thành viên 3]", "[Thành viên 4]"])
    d.setdefault("giang_vien", "[điền tên giảng viên]")
    for k in ("editmode_ket_qua", "playmode_ket_qua", "audit_ket_qua", "preflight_ket_qua", "building_cube_ket_qua", "fps_ghi_chu", "ghi_chu_choi_thu"):
        d.setdefault(k, None)
    return d

def val(x, default="chưa chạy"):
    return default if x in (None, "") else str(x)

# ------------------------------------------------------------------ content (Vietnamese)
MENU = [
    ("1★", "Trà Olong - Chanh tươi", "20.000đ"),
    ("1★", "Bánh lăn nướng Truyền Thống", "20.000đ"),
    ("2★", "Trà Olong - Chanh dây", "30.000đ"),
    ("3★", "Trà Olong - Xoài", "30.000đ"),
    ("4★", "Trà Olong - Đào", "30.000đ"),
    ("5★", "Trà Olong - Quả mọng, Mãng cầu", "30.000đ"),
]
UPGRADES = [
    ("Thùng đá lớn", "Chứa thêm 20 đá", "150.000đ"),
    ("Tủ kho", "Thạch, bột, giấy gói chứa thêm 20", "200.000đ"),
    ("Đèn dây", "Khách kiên nhẫn hơn 15%", "250.000đ"),
    ("Mối nhập sỉ", "Nguyên liệu rẻ hơn 10%", "300.000đ"),
    ("Nhân viên phụ", "Tự nhận đơn ở bàn, lương 30.000đ mỗi đêm (cần 3★)", "350.000đ"),
    ("Bảng menu vàng", "Mọi đơn trả thêm 10%", "400.000đ"),
]
CUSTOMERS = [
    ("Học sinh", "kiên nhẫn 180 giây", "trả 100%"),
    ("Gia đình", "kiên nhẫn 270 giây", "trả 100%"),
    ("Nhân viên văn phòng", "kiên nhẫn 135 giây", "trả 115%"),
    ("Khách quen", "kiên nhẫn 225 giây", "trả 120%"),
    ("Nhà phê bình (từ 3★)", "kiên nhẫn 150 giây", "làm chuẩn và nhanh thì gấp đôi, làm dở thì bị trừ uy tín"),
]
NIGHTS = [
    ("Trời quang", "đêm bình thường"), ("Đêm mưa", "mưa trên phố"), ("Đêm nóng", "tốn gấp đôi đá"),
    ("Mất điện", "21:00 đến 21:20 không có khách mới"), ("Hội phố", "20:00 đến 21:00 khách ùa đến"),
    ("Thanh tra", "từ ngày 4; phục vụ từ 70% và chất lượng trung bình từ 75 thì thưởng 50.000đ, không thì phạt tối đa 20.000đ"),
]
LESSONS = [
    ("Bài 3", "Địa hình Terrain hai đầu phố", "Editor/TerrainBuilder.cs, StreetEndTerrains trong scene"),
    ("Bài 4, 6", "Vật lý: Rigidbody, trigger, joint, PhysicsMaterial", "Props/ (PuddleSplashTrigger, DiscardedPropSpawner, HingeJoint, SpringJoint)"),
    ("Bài 5", "UI Toolkit nâng cao, kéo thả, lưu cài đặt", "UI/Menu/DragCardManipulator.cs, PlayerPrefsSettingsStore"),
    ("Bài 5, 6", "Audio Mixer, thang decibel, nhóm Master/Sfx/Ambient", "Audio/AudioDecibel.cs, AM_TramChanh.mixer"),
    ("Bài 7", "Hệ thống hạt: mưa, hơi nước, vệt đèn hậu, dây điện", "Effects/, Editor/EffectsBuilder.cs"),
    ("Bài 8", "AI động vật phố: FSM, tầm nhìn, A*, steering, LOD", "People/AnimalBrain.cs, WaypointGraph.cs"),
]


# ------------------------------------------------------------------ DOCX
def build_docx(stat, d):
    from docx import Document
    from docx.shared import Pt, Cm, RGBColor
    from docx.enum.text import WD_ALIGN_PARAGRAPH
    doc = Document()
    sec = doc.sections[0]
    sec.left_margin = sec.right_margin = Cm(2.2)
    st = doc.styles["Normal"]; st.font.name = "Calibri"; st.font.size = Pt(11)
    for h, sz in (("Heading 1", 16), ("Heading 2", 13)):
        doc.styles[h].font.name = "Calibri"; doc.styles[h].font.size = Pt(sz)
        doc.styles[h].font.color.rgb = RGBColor(0x14, 0x4A, 0x32)

    def para(t, bold=False, italic=False, align=None, size=None):
        p = doc.add_paragraph(); r = p.add_run(t); r.bold = bold; r.italic = italic
        if size: r.font.size = Pt(size)
        if align: p.alignment = align
        return p
    def bullets(items):
        for t in items: doc.add_paragraph(t, style="List Bullet")
    def table(header, rows, widths=None):
        t = doc.add_table(rows=1, cols=len(header)); t.style = "Light Grid Accent 1"
        for i, h in enumerate(header):
            t.rows[0].cells[i].text = h
            for r in t.rows[0].cells[i].paragraphs[0].runs: r.bold = True
        for row in rows:
            cells = t.add_row().cells
            for i, v in enumerate(row): cells[i].text = str(v)
        doc.add_paragraph()
    def figure(slot, width=14.5):
        p, cap = pick_image(slot)
        if p:
            doc.add_picture(str(p), width=Cm(width)); doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
        else:
            para("[Chỗ để ảnh: " + SLOTS[slot][0] + "]", italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
        para("Hình. " + cap, italic=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=9)

    para("BÁO CÁO ĐỒ ÁN NHÓM", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=14)
    para("TRẠM CHANH", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=28)
    para("Game mô phỏng quầy trà chanh và bánh lăn nướng vỉa hè trên phố đêm", align=WD_ALIGN_PARAGRAPH.CENTER, size=13)
    para("Môn học: Phát triển Ứng dụng Game Nâng cao  |  Unity 6 (6000.6.0f1), Universal Render Pipeline", align=WD_ALIGN_PARAGRAPH.CENTER)
    para(d["nhom"] + "  |  Giảng viên: " + d["giang_vien"], align=WD_ALIGN_PARAGRAPH.CENTER)
    para("Thành viên: " + ", ".join(d["thanh_vien"]), align=WD_ALIGN_PARAGRAPH.CENTER)
    para("Cập nhật " + d["ngay_cap_nhat"] + " theo commit " + stat["head"], italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
    figure("20_phuong_tien_mua.png", 13)
    doc.add_page_break()

    doc.add_heading("1. Giới thiệu", 1)
    para("Trạm Chanh đặt người chơi sau một quầy trà trái cây và bánh lăn nướng trên con phố dài 500 m, mở cửa từ 18:00 đến 24:00 mỗi đêm. Khách ngồi ở bàn nhựa bên đường hoặc chạy xe máy tấp vào mua mang đi. Người chơi nhận đơn, pha trà, nướng bánh, đặt lên quầy giao rồi mang ra đúng người. Chơi nhiều đêm liên tiếp, kiếm tiền, nhập nguyên liệu, nâng cấp quầy và tăng số sao uy tín.")
    para("Thực đơn, giá và bảng hiệu là của chủ quán, lấy từ ảnh và thông tin chủ quán cung cấp, nằm trong dữ liệu chứ không viết cứng trong mã. Tên quầy trên bảng hiệu là \"Trạm Chanh\".")
    figure("10_quay_nhin_tu_pho.png")

    doc.add_heading("2. Cách chơi", 1)
    para("Một đêm gồm sáu bước:")
    bullets([
        "Nhận đơn: đi tới bàn có khách chờ hoặc xe máy đỗ lề đường, nhìn vào đó và bấm E. Cửa sổ gọi món mở ra, nhập đơn rồi gửi vào quầy.",
        "Làm món: lấy túi trà, thêm thạch, đá, lắc, lau túi; hoặc đổ bột, nướng, lật, cắt, phết sốt, cuộn, gói bánh.",
        "Đặt món đã xong lên quầy giao.",
        "Giao: cầm món từ quầy, mang tới đúng bàn và bấm E. Giao nhầm bàn sẽ bị từ chối.",
        "Giao từng phần: đơn có cả nước và bánh có thể giao nước trước; đơn chỉ tính tiền khi giao đủ.",
        "Hết đêm lúc 24:00: bảng tổng kết ngày, rồi cửa hàng nhà cung cấp để mua nguyên liệu và nâng cấp.",
    ])
    table(["Phím", "Việc"], [
        ("W A S D, chuột", "Di chuyển, nhìn quanh"), ("E hoặc chuột trái", "Dùng thứ đang ngắm vào"),
        ("F hoặc chuột phải", "Dùng món đang cầm"), ("R", "Bước tiếp theo khi làm bánh"),
        ("B", "Mua gấp nguyên liệu ở cửa hàng góc phố, giá gấp đôi, cách nhau 30 giây"),
        ("V", "Đổi góc nhìn thứ nhất / thứ ba"), ("Esc", "Tạm dừng, chỉnh âm lượng và tốc độ chuột"),
        ("F1", "Bảng ghi công"),
    ])
    figure("12_hud_dem_choi.png")
    figure("13_nhap_don.png")

    doc.add_heading("3. Các hệ thống gameplay", 1)
    doc.add_heading("3.1 Thực đơn và tiến trình sao", 2)
    para("Uy tín tính bằng điểm, 100 điểm bằng một sao, tối đa 5 sao. Phục vụ tốt tăng điểm, khách bỏ đi làm giảm điểm. Càng nhiều sao càng mở thêm vị trà. Món cơ bản là Trà Olong - Chanh tươi; các vị khác là nhãn đơn riêng có tên và giá riêng, nhưng được pha ở cùng một trạm.")
    table(["Mở khóa", "Món", "Giá"], MENU)
    doc.add_heading("3.2 Tiền, giá bán và chất lượng", 2)
    para("Giá mỗi món lấy từ thực đơn. Chất lượng món chia ba bậc (Kém, Tốt, Hoàn hảo) và ảnh hưởng tới số tiền nhận. Phục vụ nhanh, khi khách còn nhiều kiên nhẫn, được cộng thêm tiền. Số tiền được làm tròn tới 500đ.")
    doc.add_heading("3.3 Kho nguyên liệu và nhà cung cấp", 2)
    para("Đá, thạch, bột và giấy gói có sức chứa giới hạn. Hết nguyên liệu thì khách đang chờ món đó bỏ đi. Cuối ngày người chơi vào màn nhà cung cấp, thấy dự báo đêm sau, kéo thẻ nguyên liệu và nâng cấp vào giỏ mua. Giữa đêm có thể bấm B để mua gấp 5 đơn vị của thứ đang thiếu nhất, giá gấp đôi.")
    figure("14_nha_cung_cap.png")
    doc.add_heading("3.4 Nâng cấp", 2)
    table(["Nâng cấp", "Tác dụng", "Giá"], UPGRADES)
    doc.add_heading("3.5 Khách hàng", 2)
    para("Mỗi khách thuộc một loại, quyết định độ kiên nhẫn và mức trả. Thanh kiên nhẫn cạn thì khách bỏ đi. Nhà phê bình chỉ xuất hiện từ 3 sao.")
    table(["Loại khách", "Kiên nhẫn", "Mức trả hoặc ghi chú"], CUSTOMERS)
    para("Chuỗi phục vụ: phục vụ liên tiếp các khách mà món không bị Kém và khách còn ít nhất 1/3 kiên nhẫn thì mỗi đơn sau được cộng thêm 5% giá, tối đa 25%. Một món Kém, bán chậm hoặc khách bỏ đi sẽ làm chuỗi về 0. Mỗi đêm mới tính lại từ đầu.")
    doc.add_heading("3.6 Sự kiện đêm, mục tiêu ngày và độ khó", 2)
    table(["Sự kiện", "Ảnh hưởng"], NIGHTS)
    para("Mỗi ngày có một mục tiêu số khách cần phục vụ, với tỉ lệ phục vụ tối thiểu 70%, đạt thì nhận thưởng. Có ba mức độ khó: Chill, Normal, Rush.")
    figure("15_tong_ket_ngay.png")

    doc.add_heading("4. Kiến trúc kỹ thuật", 1)
    para("Mã được chia thành " + str(stat["asmdef"]) + " assembly (asmdef), mỗi module một assembly, tổng cộng " + str(stat["scripts"]) + " file C# và khoảng " + f"{stat['lines']:,}".replace(",", ".") + " dòng trong thư mục Scripts. Nguyên tắc chính:")
    bullets([
        "Logic nghiệp vụ viết bằng C# thuần, không dính MonoBehaviour: dịch vụ đơn hàng, pha chế, làm bánh, giá, kho, uy tín, nâng cấp, kéo thả, AI động vật. Nhờ vậy test được bằng NUnit mà không cần bấm Play.",
        "Các phần giao tiếp qua bus sự kiện (IEventBus) với sự kiện dạng readonly struct, và đồng hồ trừu tượng IGameClock (đồng hồ thật khi chạy, đồng hồ giả khi test).",
        "Lớp MonoBehaviour mỏng, chỉ nối dữ liệu với cảnh. Mọi dịch vụ được đăng ký và nối dây ở một chỗ: TramChanhMainBootstrap.",
        "Dữ liệu (giá, thực đơn, chữ hiển thị) nằm trong ScriptableObject và bảng chuỗi, không viết cứng.",
        "Tài liệu kiến trúc chi tiết: Docs/ARCHITECTURE.md, Docs/ORDER_SYSTEM.md, Docs/INTERACTION_SYSTEM.md.",
    ])

    doc.add_heading("5. Đồ họa và giao diện", 1)
    para("Dự án dùng Universal Render Pipeline với khử răng cưa MSAA, bóng mềm và SSAO, tỉ lệ 1 đơn vị Unity bằng 1 mét. Vật liệu PBR có normal map vi chi tiết. Nhân vật dựng rig và animation tư thế ngồi, đi bộ, lái xe máy. Giao diện dựng bằng UI Toolkit với bộ kiểu dùng chung (UiStyle, HudTheme): thẻ nền xanh trà, viền cam, bo góc, nút có trạng thái rê chuột.")
    figure("11_mat_quay.png")
    figure("16_khach_ngoi_ghe.png")
    figure("17_nguoi_lai_xe.png")
    figure("18_pho_giua.png")
    figure("21_menu_cai_dat.png", 11)

    doc.add_heading("6. Đối chiếu với nội dung môn học (Bài 3 đến Bài 8)", 1)
    table(["Bài", "Nội dung", "Nơi thể hiện trong mã"], LESSONS)
    figure("19_dau_pho.png")
    para("Phím trình diễn F5 đến F9 (PresentationDemoHotkeys.cs) giúp bật nhanh mưa, đổi sự kiện đêm, hiện nhãn AI động vật, thử vật lý treo và rác, mở tổng kết ngày.")

    doc.add_heading("7. Kiểm thử và chất lượng", 1)
    para("Số liệu tĩnh được đếm trực tiếp từ mã nguồn; kết quả chạy do người chạy Unity điền vào Docs/BaoCao/so_lieu.json.")
    table(["Hạng mục", "Kết quả"], [
        ("File test", str(stat["test_files"])),
        ("Số test khai báo, EditMode (đếm tĩnh)", str(stat["editmode"])),
        ("Số test khai báo, PlayMode (đếm tĩnh)", str(stat["playmode"])),
        ("Kết quả chạy EditMode trong Unity", val(d["editmode_ket_qua"])),
        ("Kết quả chạy PlayMode trong Unity", val(d["playmode_ket_qua"])),
        ("art_contract_audit.py", val(d["audit_ket_qua"])),
        ("static_preflight.py", val(d["preflight_ket_qua"])),
        ("building_cube_check.py", val(d["building_cube_ket_qua"])),
        ("Hiệu năng (Profiler / Stats)", val(d["fps_ghi_chu"])),
    ])
    para("Số test đếm tĩnh có thể lệch số chạy thật vì một test có tham số (TestCase) chạy nhiều lần.", italic=True)

    doc.add_heading("8. Cách làm việc nhóm", 1)
    bullets([
        "Chủ quán cung cấp thực đơn, giá, ảnh tham chiếu và bảng hiệu. Mọi món, tên, logo đều từ chủ quán, không tự thêm.",
        "Mã gameplay và rà soát do một vai trò phụ trách; mô hình và hình ảnh do một vai trò khác phụ trách; một máy chạy Unity thật để kiểm tra.",
        "Quy tắc chung nằm trong AGENTS.md: làm trên nhánh riêng, không ghi đè lịch sử, báo cáo kèm bằng chứng (ảnh chụp thật, nội dung kết quả test), tài sản bên ngoài phải ghi giấy phép trong Docs/Reference/ASSET_LICENSES.md.",
        "Công cụ có hỗ trợ của trợ lý AI trong viết mã và dựng tài sản; mọi thay đổi vẫn qua rà soát và kiểm tra trước khi gộp. Chi tiết quy trình: Docs/Reference/TramChanh_AI_GameDev_Workflow.md.",
    ])

    doc.add_heading("9. Hạn chế và hướng phát triển", 1)
    bullets([
        "Cân bằng giá, độ khó và nhịp khách chưa được chỉnh sau khi chủ quán chơi nhiều đêm; hiện là bản chơi thử.",
        "Topping thạch (thêm 5.000đ) cần giao diện chọn món nên chưa làm.",
        "Cốc và túi trà chưa đổi màu theo vị; hiện chỉ có chấm màu ở thẻ đơn.",
        "Chỉ có thực đơn chủ quán đã duyệt (trà Olong các vị, bánh lăn Truyền Thống); các vị bánh và cỡ bánh khác chờ chủ quán duyệt.",
        "Bài kiểm tra tĩnh static_preflight.py báo FAIL ở 8 tham chiếu GUID tới gói URP, vì các gói này nằm ngoài repo (cache của Unity); cần ghi vào Automation/preflight_external_guids.txt hoặc kiểm tra trên máy có Unity.",
        "Số liệu chạy thật của Unity (EditMode, PlayMode, Profiler) cần được điền trước khi nộp.",
    ])

    doc.add_heading("Phụ lục: tài liệu trong repo", 1)
    bullets(["README.md: cách chơi, mở project, kiểm tra chất lượng", "Docs/Design/GAMEPLAY_DESIGN.md, ROADMAP.md: thiết kế gameplay và lộ trình",
             "Docs/QA/PLAYTEST_CHECKLIST.md: danh sách kiểm tra khi chơi thử", "Docs/HUONG_DAN_BAO_CAO_NHOM.md: kịch bản bảo vệ, câu hỏi vấn đáp",
             "Docs/Design/COURSE_*.md: tài liệu từng bài trong môn học"])
    path = OUT / "BaoCao_TramChanh.docx"
    doc.save(path); return path

# ------------------------------------------------------------------ PPTX
def build_pptx(stat, d):
    from pptx import Presentation
    from pptx.util import Inches, Pt, Emu
    from pptx.dml.color import RGBColor
    from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
    from pptx.enum.shapes import MSO_SHAPE
    C = {k: RGBColor.from_string(v) for k, v in dict(bg="14291F", card="1F3D2E", orange="F27A1A", gold="FCC726", cream="F2F4EF", dim="B9CDBF", dark="0C1A13").items()}
    prs = Presentation(); prs.slide_width = Inches(13.333); prs.slide_height = Inches(7.5)
    blank = prs.slide_layouts[6]

    def slide(title=None, notes=None):
        s = prs.slides.add_slide(blank)
        s.background.fill.solid(); s.background.fill.fore_color.rgb = C["bg"]
        if title:
            bar = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.6), Inches(0.55), Inches(0.12), Inches(0.7)); bar.fill.solid(); bar.fill.fore_color.rgb = C["orange"]; bar.line.fill.background()
            text(s, title, 0.9, 0.45, 11.5, 0.9, 32, C["gold"], bold=True)
        if notes: s.notes_slide.notes_text_frame.text = notes
        return s
    def text(s, t, x, y, w, h, size=18, color=None, bold=False, align=None, anchor=None):
        tb = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h)); tf = tb.text_frame; tf.word_wrap = True
        if anchor: tf.vertical_anchor = anchor
        lines = t if isinstance(t, list) else [t]
        for i, ln in enumerate(lines):
            p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
            r = p.add_run(); r.text = ln; r.font.size = Pt(size); r.font.bold = bold; r.font.color.rgb = color or C["cream"]; r.font.name = "Calibri"
            if align: p.alignment = align
            p.space_after = Pt(6)
        return tb
    def card(s, x, y, w, h, title, lines, tsize=18, lsize=15):
        b = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h)); b.adjustments[0] = 0.06
        b.fill.solid(); b.fill.fore_color.rgb = C["card"]; b.line.color.rgb = C["orange"]; b.line.width = Pt(1.25)
        text(s, title, x + 0.2, y + 0.12, w - 0.4, 0.5, tsize, C["gold"], bold=True)
        text(s, lines, x + 0.2, y + 0.65, w - 0.4, h - 0.75, lsize, C["cream"])
    def image(s, slot, x, y, w, h):
        p, cap = pick_image(slot)
        if p:
            from PIL import Image
            iw, ih = Image.open(p).size; sc = min(w / iw, h / ih)
            pw, ph = iw * sc, ih * sc
            s.shapes.add_picture(str(p), Inches(x + (w - pw) / 2), Inches(y), Inches(pw), Inches(ph))
            if "ảnh cũ" in cap: text(s, "ảnh cũ, chưa chụp lại", x, y + ph + 0.02, w, 0.3, 10, C["dim"], align=PP_ALIGN.CENTER)
        else:
            b = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h)); b.fill.solid(); b.fill.fore_color.rgb = C["dark"]; b.line.color.rgb = C["dim"]
            text(s, "[chưa có ảnh] " + SLOTS[slot][0], x + 0.2, y + h / 2 - 0.3, w - 0.4, 0.8, 14, C["dim"], align=PP_ALIGN.CENTER)
    def table(s, header, rows, x, y, w, colw, size=14, rowh=0.42):
        sh = s.shapes.add_table(len(rows) + 1, len(header), Inches(x), Inches(y), Inches(w), Inches(rowh * (len(rows) + 1))); t = sh.table
        for i, cw in enumerate(colw): t.columns[i].width = Inches(cw)
        for r in range(len(rows) + 1):
            for c in range(len(header)):
                cell = t.cell(r, c); cell.text = header[c] if r == 0 else str(rows[r - 1][c])
                cell.fill.solid(); cell.fill.fore_color.rgb = C["orange"] if r == 0 else (C["card"] if r % 2 else C["bg"])
                for p in cell.text_frame.paragraphs:
                    for run in p.runs: run.font.size = Pt(size); run.font.name = "Calibri"; run.font.bold = (r == 0); run.font.color.rgb = RGBColor(255, 255, 255) if r == 0 else C["cream"]

    # 1 title
    s = slide(notes="Giới thiệu tên game, môn học, nhóm. Một câu: đây là game mô phỏng quản lý và pha chế, người chơi tự tay làm trà và nướng bánh.")
    image(s, "20_phuong_tien_mua.png", 6.9, 1.3, 5.9, 3.5)
    text(s, "TRẠM CHANH", 0.8, 1.7, 6.2, 1.2, 60, C["gold"], bold=True)
    text(s, "Game mô phỏng quầy trà chanh và bánh lăn nướng vỉa hè trên phố đêm", 0.8, 3.0, 6.0, 1.2, 22)
    text(s, ["Phát triển Ứng dụng Game Nâng cao", "Unity 6 · Universal Render Pipeline", d["nhom"] + " · " + ", ".join(d["thanh_vien"])], 0.8, 5.2, 11.5, 1.5, 15, C["dim"])
    # 2 idea
    s = slide("Ý tưởng", "Nêu bối cảnh: phố đêm Việt Nam dài 500 m, mở cửa 18:00 đến 24:00. Nhấn mạnh thực đơn và bảng hiệu là của chủ quán thật.")
    image(s, "10_quay_nhin_tu_pho.png", 0.7, 1.6, 7.2, 4.6)
    card(s, 8.2, 1.6, 4.5, 2.2, "Người chơi làm gì", ["Nhận đơn, pha trà, nướng bánh, giao đúng bàn, trước khi khách hết kiên nhẫn"])
    card(s, 8.2, 4.0, 4.5, 2.2, "Vì sao thú vị", ["Quản lý tiền, kho, nâng cấp và uy tín qua nhiều đêm"])
    # 3 loop
    s = slide("Một đêm bán hàng", "Đi qua sáu bước, chỉ vào từng ô. Hết đêm 24:00 thì sang màn nhà cung cấp.")
    steps = ["Nhận đơn\nbấm E ở bàn", "Làm món\ntrà hoặc bánh", "Đặt lên\nquầy giao", "Giao đúng\nbàn", "Tổng kết\n24:00", "Nhà cung cấp\nnhập hàng"]
    for i, t in enumerate(steps):
        x = 0.7 + i * 2.05
        b = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(2.4), Inches(1.85), Inches(1.6)); b.fill.solid(); b.fill.fore_color.rgb = C["orange"] if i < 4 else C["card"]; b.line.fill.background()
        text(s, t.split("\n"), x + 0.05, 2.55, 1.75, 1.4, 16, RGBColor(255, 255, 255), bold=True, align=PP_ALIGN.CENTER)
        text(s, str(i + 1), x + 0.7, 1.9, 0.5, 0.5, 20, C["gold"], bold=True, align=PP_ALIGN.CENTER)
    text(s, "Phím chính: W A S D di chuyển · E dùng · F dùng món cầm · R bước làm bánh · B mua gấp · V đổi góc nhìn · Esc tạm dừng", 0.7, 5.0, 12, 0.8, 16, C["dim"])
    # 4 menu
    s = slide("Thực đơn và tiến trình sao", "Đây là thực đơn của chủ quán. Sao tăng khi phục vụ tốt, mở thêm vị trà.")
    table(s, ["Mở khóa", "Món", "Giá"], MENU, 0.7, 1.7, 7.4, [1.2, 4.6, 1.6], 16, 0.55)
    card(s, 8.5, 1.7, 4.2, 3.6, "Uy tín", ["100 điểm = 1 sao, tối đa 5 sao", "Phục vụ tốt: cộng điểm", "Khách bỏ đi: trừ điểm"])
    # 5 management
    s = slide("Quản lý quầy: tiền, kho, nâng cấp", "Hết nguyên liệu thì khách bỏ đi. Cuối ngày vào nhà cung cấp kéo thẻ vào giỏ. Giữa đêm bấm B mua gấp, giá gấp đôi.")
    image(s, "14_nha_cung_cap.png", 0.7, 1.6, 6.0, 3.6)
    table(s, ["Nâng cấp", "Giá"], [(u[0] + ": " + u[1], u[2]) for u in UPGRADES], 7.0, 1.6, 5.8, [4.7, 1.1], 12, 0.62)
    # 6 customers
    s = slide("Khách hàng và sự kiện đêm", "Năm loại khách, sáu loại sự kiện. Nhà phê bình xuất hiện từ 3 sao; chuỗi phục vụ thưởng tới 25%.")
    table(s, ["Khách", "Kiên nhẫn", "Mức trả"], CUSTOMERS[:4], 0.7, 1.6, 6.2, [2.8, 1.8, 1.6], 14, 0.5)
    card(s, 0.7, 4.4, 6.2, 2.3, "Nhà phê bình và chuỗi phục vụ", ["Nhà phê bình (từ 3★): làm chuẩn và nhanh thì tiền gấp đôi", "Chuỗi phục vụ: mỗi đơn liên tiếp +5%, tối đa +25%"], 17, 14)
    table(s, ["Sự kiện", "Ảnh hưởng"], NIGHTS, 7.2, 1.6, 5.5, [1.6, 3.9], 13, 0.7)
    # 7 architecture
    s = slide("Kiến trúc", "Logic C# thuần tách khỏi MonoBehaviour nên test được bằng NUnit không cần Play. Giao tiếp qua IEventBus và IGameClock.")
    layers = [("Dữ liệu", "ScriptableObject, bảng chuỗi"), ("Domain C# thuần", "đơn hàng, pha chế, giá, kho, uy tín, AI"), ("IEventBus · IGameClock", "sự kiện readonly struct, đồng hồ thật hoặc giả"), ("MonoBehaviour mỏng", "nối dữ liệu với cảnh"), ("TramChanhMainBootstrap", "đăng ký và nối mọi dịch vụ")]
    for i, (a, b) in enumerate(layers):
        y = 1.6 + i * 0.95
        r = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(0.7), Inches(y), Inches(7.2), Inches(0.8)); r.fill.solid(); r.fill.fore_color.rgb = C["card"]; r.line.color.rgb = C["orange"]
        text(s, a, 0.9, y + 0.05, 3.0, 0.7, 17, C["gold"], bold=True, anchor=MSO_ANCHOR.MIDDLE); text(s, b, 3.9, y + 0.05, 3.9, 0.7, 14, anchor=MSO_ANCHOR.MIDDLE)
    for i, (n, l) in enumerate([(str(stat["asmdef"]), "assembly"), (str(stat["scripts"]), "file C#"), (f"{stat['lines']:,}".replace(",", "."), "dòng mã"), (str(stat["editmode"] + stat["playmode"]), "test khai báo")]):
        x = 8.4 + (i % 2) * 2.3; y = 1.6 + (i // 2) * 2.0
        text(s, n, x, y, 2.2, 0.9, 38, C["gold"], bold=True, align=PP_ALIGN.CENTER); text(s, l, x, y + 0.9, 2.2, 0.5, 15, C["dim"], align=PP_ALIGN.CENTER)
    # 8 visuals
    s = slide("Đồ họa và giao diện", "URP với MSAA, bóng mềm, SSAO; vật liệu PBR. UI Toolkit với bộ kiểu dùng chung: thẻ xanh trà, viền cam.")
    image(s, "12_hud_dem_choi.png", 0.7, 1.6, 6.0, 3.4); image(s, "11_mat_quay.png", 6.9, 1.6, 5.8, 3.4)
    text(s, "URP · MSAA · bóng mềm · SSAO · vật liệu PBR · UI Toolkit (UiStyle, HudTheme)", 0.7, 5.6, 12, 0.6, 16, C["dim"])
    # 9 people
    s = slide("Nhân vật và con phố", "Khách ngồi ghế đẩu, khách lái xe tấp vào mua mang đi; phố 500 m có hai cổng và địa hình ngoài cổng.")
    image(s, "16_khach_ngoi_ghe.png", 0.5, 1.6, 4.1, 3.2); image(s, "17_nguoi_lai_xe.png", 4.7, 1.6, 4.1, 3.2); image(s, "18_pho_giua.png", 8.9, 1.6, 4.1, 3.2)
    # 10 lessons
    s = slide("Đối chiếu nội dung môn học", "Mỗi bài có phần tương ứng trong mã; nêu tên file khi hội đồng hỏi.")
    table(s, ["Bài", "Nội dung", "Trong mã"], LESSONS, 0.7, 1.6, 12.0, [1.2, 5.2, 5.6], 13, 0.7)
    # 11 QA
    s = slide("Kiểm thử và chất lượng", "Số tĩnh đếm từ mã. Kết quả chạy thật do người chạy Unity điền vào so_lieu.json; nếu ô nào ghi 'chưa chạy' thì nói thẳng là chưa chạy.")
    table(s, ["Hạng mục", "Kết quả"], [("Test khai báo EditMode (đếm tĩnh)", stat["editmode"]), ("Test khai báo PlayMode (đếm tĩnh)", stat["playmode"]), ("Chạy EditMode trong Unity", val(d["editmode_ket_qua"])), ("Chạy PlayMode trong Unity", val(d["playmode_ket_qua"])), ("art_contract_audit.py", val(d["audit_ket_qua"])), ("static_preflight.py", val(d["preflight_ket_qua"])), ("building_cube_check.py", val(d["building_cube_ket_qua"]))], 0.7, 1.6, 12.0, [5.0, 7.0], 15, 0.55)
    # 12 teamwork
    s = slide("Cách làm việc nhóm", "Chủ quán cung cấp thực đơn và ảnh. Có quy tắc chung AGENTS.md. Báo cáo luôn kèm bằng chứng.")
    card(s, 0.7, 1.6, 3.9, 3.4, "Chủ quán", ["Cung cấp thực đơn, giá, ảnh tham chiếu, bảng hiệu", "Không tự thêm món hay logo"])
    card(s, 4.7, 1.6, 3.9, 3.4, "Quy tắc chung", ["Nhánh riêng, không ghi đè lịch sử", "Báo cáo kèm ảnh chụp thật và kết quả test", "Tài sản ngoài ghi giấy phép"])
    card(s, 8.7, 1.6, 3.9, 3.4, "Công cụ", ["Có hỗ trợ của trợ lý AI khi viết mã và dựng tài sản", "Mọi thay đổi vẫn rà soát và kiểm tra trước khi gộp"])
    # 13 demo
    s = slide("Demo trực tiếp", "Người điều khiển cố định, ba bạn còn lại nói. F5 mưa, F6 đổi sự kiện đêm, F7 nhãn AI động vật, F8 vật lý treo và rác, F9 tổng kết ngày. Kiểm tra lại phím trước giờ bảo vệ.")
    table(s, ["Phím", "Việc"], [("F5", "Bật hoặc tắt mưa"), ("F6", "Đổi sự kiện đêm"), ("F7", "Nhãn trạng thái AI động vật"), ("F8", "Lắc vật treo, ném rác vật lý"), ("F9", "Tổng kết ngày và nhà cung cấp")], 0.7, 1.7, 6.0, [1.2, 4.8], 16, 0.65)
    image(s, "20_phuong_tien_mua.png", 7.2, 1.7, 5.6, 3.4)
    # 14 limits
    s = slide("Hạn chế và hướng phát triển", "Nói thẳng những gì chưa làm. Đây là điểm cộng về sự trung thực.")
    card(s, 0.7, 1.6, 5.9, 4.6, "Chưa làm", ["Cân bằng giá và độ khó sau khi chủ quán chơi nhiều đêm", "Topping thạch +5.000đ", "Cốc và túi trà đổi màu theo vị", "Các vị bánh và cỡ bánh khác, chờ chủ quán duyệt"], 18, 15)
    card(s, 6.8, 1.6, 5.9, 4.6, "Cần xác nhận trước khi nộp", ["Kết quả EditMode và PlayMode chạy thật trong Unity", "Số liệu hiệu năng từ Profiler", "static_preflight báo FAIL vì tham chiếu gói URP nằm ngoài repo"], 18, 15)
    # 15 thanks
    s = slide(notes="Cảm ơn và mời câu hỏi. Chuẩn bị 16 câu hỏi trong Docs/HUONG_DAN_BAO_CAO_NHOM.md.")
    text(s, "Cảm ơn thầy cô đã lắng nghe", 0.8, 2.6, 11.7, 1.2, 44, C["gold"], bold=True, align=PP_ALIGN.CENTER)
    text(s, "Hỏi đáp", 0.8, 4.0, 11.7, 0.8, 28, C["cream"], align=PP_ALIGN.CENTER)
    path = OUT / "ThuyetTrinh_TramChanh.pptx"
    prs.save(path); return path

if __name__ == "__main__":
    stat = count_static(); data = load_data()
    print("static:", stat)
    print(build_docx(stat, data)); print(build_pptx(stat, data))
