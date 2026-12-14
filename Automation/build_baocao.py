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
    "10_quay_nhin_tu_pho.png": ("Quầy Trạm Chanh nhìn từ phía phố, bảng hiệu và bảng thực đơn", None),
    "11_mat_quay.png": ("Mặt quầy: bếp nướng bánh, khay thạch, giấy gói, thùng đá", None),
    "12_hud_dem_choi.png": ("Giao diện trong đêm: thẻ đơn, thanh kiên nhẫn, kho, tiền, sao", None),
    "13_nhap_don.png": ("Khung nhập đơn mở khi bấm E ở bàn có khách", None),
    "14_nha_cung_cap.png": ("Màn nhà cung cấp: nguyên liệu và nâng cấp trong khung cuộn, giỏ mua, dự báo đêm sau", None),
    "15_tong_ket_ngay.png": ("Bảng tổng kết cuối ngày với số sao uy tín (mở bằng phím F9)", None),
    "16_khach_ngoi_ghe.png": ("Khách ngồi ghế đẩu ở bàn nhựa bên đường", None),
    "17_nguoi_lai_xe.png": ("Khách lái xe máy tấp vào lề mua mang đi", None),
    "18_pho_giua.png": ("Giữa con phố 500 m, nhìn dọc phố", None),
    "19_dau_pho.png": ("Đầu phố phía đông: cổng đại lộ và địa hình phía sau", None),
    "20_phuong_tien_mua.png": ("Đêm mưa trên phố (bật bằng phím F5)", None),
    "21_menu_cai_dat.png": ("Menu tạm dừng: thanh trượt cài đặt và nút Về menu chính", None),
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
    # thanh_vien: list of {"ho_ten", "mssv", "lop", "email"} (a plain name string also works); missing fields print as [ ... ]
    d.setdefault("thanh_vien", [{} for _ in range(4)])
    d.setdefault("giang_vien", "[Học vị, họ tên giảng viên]")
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
# (name, effect, stars needed, price), as in Scripts/Core/UpgradeBook.cs and the supplier screen
UPGRADES = [
    ("Thùng đá lớn", "Chứa thêm 20 đá", "0★", "150.000đ"),
    ("Tủ kho", "Thạch, bột, giấy gói chứa thêm 20", "1★", "200.000đ"),
    ("Đèn dây", "Khách kiên nhẫn hơn 15%", "2★", "250.000đ"),
    ("Mối nhập sỉ", "Nguyên liệu rẻ hơn 10%", "3★", "300.000đ"),
    ("Nhân viên phụ", "Tự nhận đơn ở bàn, lương 30.000đ mỗi đêm", "3★", "350.000đ"),
    ("Bảng menu vàng", "Mọi đơn trả thêm 10%", "4★", "400.000đ"),
]
KEYS = [
    ("W A S D, chuột", "Di chuyển, nhìn quanh"), ("E hoặc chuột trái", "Dùng thứ đang ngắm vào (quầy, bàn, xe)"),
    ("F hoặc chuột phải", "Dùng món đang cầm"), ("R", "Bước tiếp theo khi làm bánh"),
    ("B", "Mua gấp nguyên liệu ở cửa hàng góc phố, giá gấp đôi, cách nhau 30 giây"),
    ("V", "Đổi góc nhìn thứ nhất / thứ ba"), ("H", "Mở hướng dẫn"), ("Esc", "Tạm dừng, chỉnh âm lượng và tốc độ chuột"),
    ("F1", "Bảng ghi công"), ("F5 đến F9", "Phím trình diễn: mưa, sự kiện đêm, nhãn AI, vật lý, tổng kết ngày"),
]
LIMITS = [
    "Cân bằng giá, độ khó và nhịp khách chưa được chỉnh sau khi chủ quán chơi nhiều đêm; hiện là bản chơi thử.",
    "Topping thạch (thêm 5.000đ) cần giao diện chọn món nên chưa làm.",
    "Cốc và túi trà chưa đổi màu theo vị.",
    "Chỉ có thực đơn chủ quán đã duyệt (trà Olong các vị, bánh lăn Truyền Thống); các vị bánh và cỡ bánh khác chờ chủ quán duyệt.",
    "Hiệu năng mới đo trong Unity Editor; chưa đo trên bản build độc lập.",
    "Ở một số góc nhìn gần, bóng đèn tròn trên quầy bị hiệu ứng bloom làm trắng thay vì vàng ấm.",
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


# ------------------------------------------------------------------ DOCX (bố cục theo mẫu báo cáo của Khoa CNTT, Trường Đại học Đà Lạt)
SCRIPT_MODULES = [
    ("Core", "Dịch vụ lõi, khởi tạo cảnh (bootstrap), thực đơn, giá, uy tín, nâng cấp, sự kiện đêm"),
    ("Orders", "Đơn hàng, hàng đợi phiếu ở quầy, kệ món đã xong"),
    ("Drinks", "Trạm pha trà: túi trà, thạch, đá, lắc"),
    ("Cakes", "Trạm bánh lăn: đổ bột, nướng, lật, cắt, phết sốt, cuộn, gói"),
    ("Customers", "Loại khách, độ kiên nhẫn, nhà phê bình"),
    ("Lobby", "Bàn, điểm đỗ xe máy, nhận và giao đơn"),
    ("Interaction", "Điều khiển người chơi, ngắm và tương tác"),
    ("People", "Nhân vật, người đi đường, xe máy, AI động vật"),
    ("Props", "Vật lý: vật treo, rác, vũng nước"),
    ("Effects", "Hiệu ứng hạt: mưa, hơi nước, đèn"),
    ("Audio", "Âm thanh, Audio Mixer"),
    ("Save", "Lưu tiến trình và cài đặt"),
    ("Stall", "Lắp ráp quầy và các điểm neo"),
    ("UI", "Giao diện UI Toolkit: HUD, nhập đơn, tạm dừng, tổng kết, nhà cung cấp"),
    ("Editor", "Công cụ trong Unity Editor: dựng prefab, kiểm tra, chụp ảnh"),
    ("Debug", "Công cụ gỡ lỗi khi chạy"),
]

REFERENCES = [
    "Unity Technologies. Unity Manual (Unity 6). Truy cập tháng 12/2026, từ https://docs.unity3d.com/Manual/index.html",
    "Unity Technologies. Universal Render Pipeline. Truy cập tháng 12/2026, từ https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/manual/index.html",
    "Unity Technologies. Input System. Truy cập tháng 12/2026, từ https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/index.html",
    "Unity Technologies. UI Toolkit. Truy cập tháng 12/2026, từ https://docs.unity3d.com/Manual/UIElements.html",
    "Unity Technologies. Unity Test Framework. Truy cập tháng 12/2026, từ https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/index.html",
    "Microsoft. C# documentation. Truy cập tháng 12/2026, từ https://learn.microsoft.com/dotnet/csharp/",
    "Git LFS. Git Large File Storage. Truy cập tháng 12/2026, từ https://git-lfs.com/",
    "Tài liệu học phần Phát triển Ứng dụng Game Nâng cao, Bài 3 đến Bài 8.",
]


def members(d):
    """Members as dicts (ho_ten, mssv, lop, email). Accepts strings in so_lieu.json for backward compatibility."""
    out = []
    for m in d["thanh_vien"]:
        if isinstance(m, dict):
            e = {k: m.get(k) or "[" + v + "]" for k, v in (("ho_ten", "Họ và tên"), ("mssv", "MSSV"), ("lop", "Lớp"), ("email", "Email"))}
            e["vai_tro"] = m.get("vai_tro") or ""
            e["cong_viec"] = m.get("cong_viec") or ["[điền công việc]"]
            out.append(e)
        else:
            out.append({"ho_ten": str(m), "mssv": "[MSSV]", "lop": "[Lớp]", "email": "[Email]", "vai_tro": "", "cong_viec": ["[điền công việc]"]})
    return out


def build_docx(stat, d):
    from docx import Document
    from docx.shared import Pt, Cm, RGBColor
    from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
    from docx.enum.section import WD_SECTION
    from docx.enum.table import WD_TABLE_ALIGNMENT
    from docx.oxml import OxmlElement
    from docx.oxml.ns import qn

    FONT = "Times New Roman"
    BLACK = RGBColor(0, 0, 0)
    today = datetime.date.fromisoformat(d["ngay_cap_nhat"])
    year = today.year
    mem = members(d)
    gv = d["giang_vien"]
    de_tai = "Xây dựng game mô phỏng quầy trà chanh Trạm Chanh bằng Unity"
    hoc_phan = "Phát triển Ứng dụng Game Nâng cao"

    doc = Document()
    sec = doc.sections[0]
    sec.page_width, sec.page_height = Cm(21), Cm(29.7)
    sec.top_margin = sec.bottom_margin = Cm(2.5)
    sec.left_margin, sec.right_margin = Cm(3.5), Cm(2)
    sec.footer_distance = Cm(1.2)

    def set_font(style_or_run_font, size=None, bold=None, italic=None):
        f = style_or_run_font
        f.name = FONT
        f.color.rgb = BLACK
        if size is not None: f.size = Pt(size)
        if bold is not None: f.bold = bold
        if italic is not None: f.italic = italic

    def fix_east_asia(style):
        rpr = style.element.get_or_add_rPr()
        fonts = rpr.find(qn("w:rFonts"))
        if fonts is None:
            fonts = OxmlElement("w:rFonts"); rpr.append(fonts)
        for a in ("w:asciiTheme", "w:hAnsiTheme", "w:eastAsiaTheme", "w:cstheme"):
            if fonts.get(qn(a)) is not None: del fonts.attrib[qn(a)]
        for a in ("w:ascii", "w:hAnsi", "w:eastAsia", "w:cs"):
            fonts.set(qn(a), FONT)

    normal = doc.styles["Normal"]
    set_font(normal.font, 13); fix_east_asia(normal)
    pf = normal.paragraph_format
    pf.line_spacing = 1.5; pf.space_before = Pt(0); pf.space_after = Pt(6)
    pf.first_line_indent = Cm(1.27); pf.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    for name, size, align, indent, brk in (("Heading 1", 16, WD_ALIGN_PARAGRAPH.CENTER, 0, True),
                                           ("Heading 2", 14, WD_ALIGN_PARAGRAPH.LEFT, 0, False),
                                           ("Heading 3", 13, WD_ALIGN_PARAGRAPH.LEFT, 0.6, False)):
        s = doc.styles[name]
        set_font(s.font, size, True, False); fix_east_asia(s)
        p = s.paragraph_format
        p.alignment = align; p.first_line_indent = Cm(0); p.left_indent = Cm(indent)
        p.space_before = Pt(18 if name == "Heading 1" else 8); p.space_after = Pt(12 if name == "Heading 1" else 6)
        p.line_spacing = 1.5; p.page_break_before = brk; p.keep_with_next = True
    cap = doc.styles["Caption"]
    set_font(cap.font, 13, False, True); fix_east_asia(cap)
    cap.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.first_line_indent = Cm(0)
    cap.paragraph_format.space_before = Pt(4); cap.paragraph_format.space_after = Pt(10)
    lb = doc.styles["List Bullet"]
    set_font(lb.font, 13); fix_east_asia(lb)
    lb.paragraph_format.line_spacing = 1.5; lb.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    lb.paragraph_format.space_after = Pt(3)
    for tname in ("TOC 1", "TOC 2", "TOC 3", "Table of Figures"):
        try:
            s = doc.styles[tname]
        except KeyError:
            from docx.enum.style import WD_STYLE_TYPE
            s = doc.styles.add_style(tname, WD_STYLE_TYPE.PARAGRAPH); s.base_style = normal
        set_font(s.font, 13, tname == "TOC 1", False); fix_east_asia(s)
        s.paragraph_format.first_line_indent = Cm(0); s.paragraph_format.space_after = Pt(2)
        s.paragraph_format.left_indent = Cm({"TOC 1": 0, "TOC 2": 0.5, "TOC 3": 1.0}.get(tname, 0))

    # Word re-computes the table of contents, the lists of figures and tables and the page numbers when the file opens.
    upd = OxmlElement("w:updateFields"); upd.set(qn("w:val"), "true")
    doc.settings.element.append(upd)

    # ---------------- helpers
    def para(text="", bold=False, italic=False, size=None, align=None, indent=True, space_after=None, style=None, keep=False):
        p = doc.add_paragraph(style=style)
        if text:
            r = p.add_run(text); r.bold = bold; r.italic = italic
            if size: r.font.size = Pt(size)
        if align is not None: p.alignment = align
        if not indent: p.paragraph_format.first_line_indent = Cm(0)
        if space_after is not None: p.paragraph_format.space_after = Pt(space_after)
        if keep: p.paragraph_format.keep_with_next = True
        return p

    def rich(parts, indent=True, align=None):
        """parts: list of (text, bold)."""
        p = doc.add_paragraph()
        for t, b in parts:
            r = p.add_run(t); r.bold = b
        if not indent: p.paragraph_format.first_line_indent = Cm(0)
        if align is not None: p.alignment = align
        return p

    def title(text, size=16, space_after=12):
        return para(text, bold=True, size=size, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, space_after=space_after)

    def page_break():
        doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)

    def h1(t): doc.add_heading(t, 1)
    def h2(t): doc.add_heading(t, 2)
    def h3(t): doc.add_heading(t, 3)

    def bullets(items):
        for t in items:
            doc.add_paragraph(t, style="List Bullet")

    def field(p, instr, shown=""):
        def fc(kind):
            r = p.add_run(); e = OxmlElement("w:fldChar"); e.set(qn("w:fldCharType"), kind); r._r.append(e)
        fc("begin")
        r = p.add_run(); it = OxmlElement("w:instrText"); it.set(qn("xml:space"), "preserve"); it.text = " " + instr + " "; r._r.append(it)
        fc("separate")
        p.add_run(shown)
        fc("end")

    counters = {"Hình": 0, "Bảng": 0}

    def caption(kind, text):
        counters[kind] += 1
        p = doc.add_paragraph(style="Caption")
        p.add_run(kind + " ")
        field(p, "SEQ " + kind + " \\* ARABIC", str(counters[kind]))
        p.add_run(". " + text)
        return p

    def cell_text(cell, text, bold=False, align=WD_ALIGN_PARAGRAPH.LEFT, size=12):
        cell.text = ""
        lines = str(text).split("\n")
        for i, ln in enumerate(lines):
            p = cell.paragraphs[0] if i == 0 else cell.add_paragraph()
            p.paragraph_format.first_line_indent = Cm(0); p.paragraph_format.line_spacing = 1.15
            p.paragraph_format.space_after = Pt(2); p.paragraph_format.space_before = Pt(2); p.alignment = align
            r = p.add_run(ln); r.bold = bold; r.font.size = Pt(size)

    def table(header, rows, widths, cap_text=None, size=12, center_cols=()):
        t = doc.add_table(rows=1, cols=len(header)); t.style = "Table Grid"; t.alignment = WD_TABLE_ALIGNMENT.CENTER
        t.autofit = False
        for i, h in enumerate(header):
            cell_text(t.rows[0].cells[i], h, True, WD_ALIGN_PARAGRAPH.CENTER, size)
        for row in rows:
            cells = t.add_row().cells
            for i, v in enumerate(row):
                cell_text(cells[i], v, False, WD_ALIGN_PARAGRAPH.CENTER if i in center_cols else WD_ALIGN_PARAGRAPH.LEFT, size)
        for row in t.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
        trpr = t.rows[0]._tr.get_or_add_trPr(); hdr = OxmlElement("w:tblHeader"); hdr.set(qn("w:val"), "true"); trpr.append(hdr)
        keep_table_together(t)
        if cap_text: caption("Bảng", cap_text)
        else: para("", space_after=0)
        return t

    def figure(slot, width=15.0):
        p, cap_text = pick_image(slot)
        if p:
            doc.add_picture(str(compact_jpeg(p)), width=Cm(width))
            pic = doc.paragraphs[-1]
            pic.alignment = WD_ALIGN_PARAGRAPH.CENTER; pic.paragraph_format.first_line_indent = Cm(0)
            pic.paragraph_format.keep_with_next = True; pic.paragraph_format.space_after = Pt(0)
        else:
            para("[Chỗ để ảnh: " + SLOTS[slot][0] + "]", italic=True, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, keep=True)
        caption("Hình", cap_text)

    def keep_table_together(t):
        """No row breaks across pages, and the whole table (with its caption) moves to the next page instead of splitting."""
        for row in t.rows:
            trpr = row._tr.get_or_add_trPr(); cs = OxmlElement("w:cantSplit"); cs.set(qn("w:val"), "true"); trpr.append(cs)
            for c in row.cells:
                for cp in c.paragraphs: cp.paragraph_format.keep_with_next = True

    def no_borders(t):
        tblpr = t._tbl.tblPr
        b = OxmlElement("w:tblBorders")
        for side in ("top", "left", "bottom", "right", "insideH", "insideV"):
            e = OxmlElement("w:" + side); e.set(qn("w:val"), "nil"); b.append(e)
        tblpr.append(b)

    def plain_table(rows, widths, aligns, bolds):
        t = doc.add_table(rows=0, cols=len(widths)); t.alignment = WD_TABLE_ALIGNMENT.CENTER; t.autofit = False
        no_borders(t)
        for row in rows:
            cells = t.add_row().cells
            for i, v in enumerate(row):
                cell_text(cells[i], v, bolds[i], aligns[i], 13)
                for p in cells[i].paragraphs: p.paragraph_format.line_spacing = 1.3
        for row in t.rows:
            for i, w in enumerate(widths): row.cells[i].width = Cm(w)
        keep_table_together(t)
        return t

    # ---------------- 1. bìa (section riêng, khung đôi, không đánh số trang)
    for t in ("TRƯỜNG ĐẠI HỌC ĐÀ LẠT", "KHOA CÔNG NGHỆ THÔNG TIN"):
        title(t, 16, 6)
    para("", indent=False, space_after=24)
    logo = HINH / "logo_dlu.png"
    if logo.exists() and is_image(logo):
        doc.add_picture(str(logo), width=Cm(4.6))
        doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER; doc.paragraphs[-1].paragraph_format.first_line_indent = Cm(0)
    para("", indent=False, space_after=30)
    title("BÁO CÁO TIỂU LUẬN", 18, 2)
    title("HỌC PHẦN " + hoc_phan.upper(), 14, 8)
    title("XÂY DỰNG GAME MÔ PHỎNG QUẦY TRÀ CHANH", 18, 0)
    title("“TRẠM CHANH” BẰNG UNITY", 18, 30)
    rows = [("Giảng viên hướng dẫn:", gv)]
    for i, m in enumerate(mem):
        rows.append(("Sinh viên thực hiện:" if i == 0 else "", m["mssv"] + " – " + m["ho_ten"]))
    plain_table(rows, [5.6, 8.5], [WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT], [True, False])
    para("", indent=False, space_after=40)
    para("Đà Lạt, tháng " + str(today.month) + " năm " + str(year), bold=True, italic=True, size=14, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False)

    body = doc.add_section(WD_SECTION.NEW_PAGE)
    body.page_width, body.page_height = Cm(21), Cm(29.7)
    body.top_margin = body.bottom_margin = Cm(2.5)
    body.left_margin, body.right_margin = Cm(3.5), Cm(2)
    cover_sect = doc.sections[0]._sectPr
    pgb = OxmlElement("w:pgBorders"); pgb.set(qn("w:offsetFrom"), "page")
    for side in ("top", "left", "bottom", "right"):
        e = OxmlElement("w:" + side); e.set(qn("w:val"), "thickThinSmallGap"); e.set(qn("w:sz"), "24")
        e.set(qn("w:space"), "24"); e.set(qn("w:color"), "000000"); pgb.append(e)
    cover_sect.find(qn("w:pgMar")).addnext(pgb)
    body.footer.is_linked_to_previous = False
    fp = body.footer.paragraphs[0]; fp.alignment = WD_ALIGN_PARAGRAPH.CENTER; fp.paragraph_format.first_line_indent = Cm(0)
    field(fp, "PAGE", "2")

    # ---------------- 2. nhận xét của giáo viên hướng dẫn
    title("NHẬN XÉT CỦA GIÁO VIÊN HƯỚNG DẪN", 14, 18)
    for _ in range(16):
        para("." * 120, indent=False, space_after=0)
    para("Đà Lạt, ngày … tháng … năm " + str(year), italic=True, align=WD_ALIGN_PARAGRAPH.RIGHT, indent=False, space_after=0)
    para("Giáo viên hướng dẫn", bold=True, align=WD_ALIGN_PARAGRAPH.RIGHT, indent=False, space_after=0)
    para("[Ký tên và ghi rõ họ tên]", italic=True, align=WD_ALIGN_PARAGRAPH.RIGHT, indent=False)
    page_break()

    # ---------------- 3. đề cương
    para("Trường Đại Học Đà Lạt", indent=False, space_after=0)
    para("Khoa Công Nghệ Thông Tin", bold=True, indent=False, space_after=0)
    para("--------", indent=False)
    title("ĐỀ CƯƠNG THỰC HIỆN TIỂU LUẬN", 14, 8)
    rich([("Tên đề tài: ", True), (de_tai, False)], indent=False)
    rich([("Sinh viên thực hiện:", True)], indent=False)
    table(["STT", "Họ và Tên", "MSSV", "Lớp", "Email Liên hệ"],
          [(i + 1, m["ho_ten"], m["mssv"], m["lop"], m["email"]) for i, m in enumerate(mem)],
          [1.2, 5.0, 2.4, 2.4, 4.5], None, 12, center_cols=(0,))
    rich([("Giảng viên hướng dẫn: ", True), (gv, False)], indent=False)
    rich([("1. Mục tiêu đề tài", True)], indent=False)
    bullets([
        "Xây dựng một game mô phỏng quản lý quầy trà chanh và bánh lăn nướng vỉa hè, chơi qua nhiều đêm, có tiền, kho, nâng cấp và uy tín.",
        "Áp dụng nội dung học phần (Bài 3 đến Bài 8): địa hình, vật lý, UI Toolkit và kéo thả, âm thanh, hệ thống hạt, AI động vật.",
        "Tổ chức mã nguồn theo module, tách logic khỏi MonoBehaviour để kiểm thử tự động bằng NUnit.",
        "Rèn luyện kỹ năng làm việc nhóm, quản lý mã nguồn bằng Git và viết báo cáo, thuyết trình.",
    ])
    rich([("2. Nội dung đề tài", True)], indent=False)
    for t in ("Chương 1: Tổng quan về đề tài", "Chương 2: Cơ sở lý thuyết và công nghệ",
              "Chương 3: Phân tích và thiết kế game", "Chương 4: Xây dựng game và kiểm thử"):
        rich([(t, True)], indent=False)
    rich([("3. Phần mềm và công cụ sử dụng", True)], indent=False)
    bullets([
        "Unity 6 (6000.6.0f1) với Universal Render Pipeline, ngôn ngữ C#.",
        "Các gói Unity: Input System, UI Toolkit, Unity Test Framework (NUnit), AI Navigation.",
        "Blender: dựng và xuất mô hình 3D.",
        "Git, Git LFS và GitHub: quản lý phiên bản và tệp lớn.",
        "Python 3: các script kiểm tra kho mã và dựng báo cáo.",
    ])
    rich([("4. Dự kiến kết quả đạt được", True)], indent=False)
    bullets([
        "Một bản game chơi được trong cảnh chính, có vòng chơi một đêm đầy đủ: nhận đơn, làm món, giao món, tổng kết và nhập hàng.",
        "Bộ kiểm thử tự động EditMode và PlayMode chạy được trong Unity Test Runner.",
        "Báo cáo và bài thuyết trình mô tả thiết kế, cách xây dựng và kết quả kiểm thử.",
    ])
    rich([("5. Tài liệu tham khảo", True)], indent=False)
    for i, ref in enumerate(REFERENCES[:4]):
        para("[" + str(i + 1) + "] " + ref, indent=False, space_after=2)
    para("Đà Lạt, ngày … tháng … năm " + str(year), italic=True, align=WD_ALIGN_PARAGRAPH.RIGHT, indent=False, keep=True)
    sig = [("Giáo viên hướng dẫn", "SV thực hiện"), ("", ""), ("", ""), (gv, "\n".join(m["ho_ten"] for m in mem)),
           ("", ""), ("BCN Khoa", "Tổ trưởng Bộ môn"), ("(Ký tên)", "(Ký tên)")]
    plain_table(sig, [7.5, 7.5], [WD_ALIGN_PARAGRAPH.CENTER] * 2, [True, True])
    page_break()

    # ---------------- 4. lời cảm ơn
    title("LỜI CẢM ƠN", 16, 12)
    para("Trước hết, nhóm chúng em xin gửi lời cảm ơn chân thành đến giảng viên " + gv + ", người đã hướng dẫn và góp ý cho nhóm trong suốt quá trình tìm hiểu và thực hiện tiểu luận này, từ việc chọn đề tài, thiết kế cách chơi đến cách tổ chức mã nguồn và kiểm thử.")
    para("Nhóm cũng xin cảm ơn chủ quán Trạm Chanh đã cung cấp thực đơn, giá bán, bảng hiệu và hình ảnh quầy thật để game được xây dựng sát với thực tế, cùng các thầy cô Khoa Công nghệ Thông tin, Trường Đại học Đà Lạt đã truyền đạt những kiến thức nền tảng trong quá trình học tập.")
    para("Do thời gian và kiến thức còn hạn chế, tiểu luận không tránh khỏi thiếu sót. Nhóm rất mong nhận được ý kiến đóng góp của thầy cô và các bạn để hoàn thiện sản phẩm hơn.")
    page_break()

    # ---------------- 5. mục lục, danh mục hình, danh mục bảng
    title("MỤC LỤC", 16, 12)
    p = para(indent=False); field(p, 'TOC \\o "1-3" \\h \\z \\u', "Mục lục được Word cập nhật khi mở tệp (chuột phải, chọn Update Field nếu chưa thấy).")
    h1("DANH MỤC HÌNH ẢNH")
    p = para(indent=False); field(p, 'TOC \\h \\z \\c "Hình"', "Danh mục hình được Word cập nhật khi mở tệp.")
    h1("DANH MỤC BẢNG BIỂU")
    p = para(indent=False); field(p, 'TOC \\h \\z \\c "Bảng"', "Danh mục bảng được Word cập nhật khi mở tệp.")

    # ---------------- 6. mở đầu
    h1("MỞ ĐẦU")
    para("Quán trà chanh và bánh lăn nướng trên vỉa hè là hình ảnh quen thuộc của phố đêm Việt Nam. Một quầy nhỏ phải phục vụ cùng lúc khách ngồi ghế nhựa bên đường và khách chạy xe máy tấp vào mua mang đi, trong khi người bán vừa pha trà, vừa nướng bánh, vừa tính tiền và lo nguyên liệu không bị hết giữa chừng. Nhịp làm việc dồn dập đó rất phù hợp để chuyển thành một trò chơi mô phỏng quản lý.")
    para("Xuất phát từ thực tế này, nhóm thực hiện đề tài \"" + de_tai + "\" trong học phần " + hoc_phan + ". Game đặt người chơi sau quầy Trạm Chanh trên một con phố dài 500 m, mở cửa từ 18:00 đến 24:00 mỗi đêm. Người chơi tự tay nhận đơn, pha trà, nướng bánh và giao đúng bàn; cuối đêm xem tổng kết, nhập nguyên liệu và nâng cấp quầy để phục vụ tốt hơn vào đêm sau.")
    para("Đề tài giúp nhóm vận dụng các nội dung của học phần như địa hình, vật lý, giao diện UI Toolkit, âm thanh, hệ thống hạt và trí tuệ nhân tạo cho nhân vật, đồng thời rèn luyện cách tổ chức một dự án Unity nhiều module, viết kiểm thử tự động và làm việc nhóm qua Git.")

    # ---------------- chương 1
    h1("CHƯƠNG 1. TỔNG QUAN VỀ ĐỀ TÀI")
    h2("1.1. Giới thiệu đề tài")
    para("Trạm Chanh là game mô phỏng góc nhìn thứ nhất (có thể đổi sang góc nhìn thứ ba). Người chơi đứng sau một quầy trà trái cây và bánh lăn nướng trên con phố dài 500 m. Khách ngồi ở bàn nhựa bên đường hoặc chạy xe máy tấp vào lề. Người chơi nhận đơn, pha trà, nướng bánh, đặt món lên quầy giao rồi mang ra đúng người. Chơi nhiều đêm liên tiếp, người chơi kiếm tiền, nhập nguyên liệu, nâng cấp quầy và tăng số sao uy tín.")
    para("Thực đơn, giá bán và bảng hiệu là của chủ quán, lấy từ ảnh và thông tin chủ quán cung cấp, được lưu trong dữ liệu chứ không viết cứng trong mã. Tên quầy trên bảng hiệu là \"Trạm Chanh\".")
    figure("10_quay_nhin_tu_pho.png")
    h2("1.2. Lý do chọn đề tài")
    para("Thứ nhất, một quầy bán hàng có đủ các yếu tố của game mô phỏng quản lý: thời gian giới hạn, khách hàng có độ kiên nhẫn, nguyên liệu có hạn và tiền để đầu tư. Thứ hai, đề tài có một quán thật làm hình mẫu nên thực đơn, giá và cách bày quầy có căn cứ rõ ràng. Thứ ba, con phố đêm là bối cảnh tự nhiên để thể hiện nhiều nội dung của học phần trong cùng một sản phẩm: địa hình ở hai đầu phố, vật lý của vật treo và rác, mưa và hơi nước bằng hệ thống hạt, âm thanh phố và AI của động vật đi lại.")
    h2("1.3. Mục tiêu đề tài")
    bullets([
        "Xây dựng vòng chơi một đêm hoàn chỉnh: nhận đơn, làm trà và bánh, giao món, tổng kết ngày, nhập hàng và nâng cấp.",
        "Tạo tiến trình qua nhiều đêm bằng tiền, uy tín (sao), mở khóa vị trà mới và nâng cấp quầy.",
        "Dựng bối cảnh phố đêm 500 m với khách ngồi bàn, khách đi xe máy, người đi đường và động vật.",
        "Tổ chức mã theo module có kiểm thử tự động, dữ liệu tách khỏi mã.",
    ])
    h2("1.4. Phạm vi nghiên cứu")
    bullets([
        "Game một người chơi, chạy trên máy tính cá nhân, điều khiển bằng bàn phím và chuột.",
        "Một cảnh chơi chính (SCN_TramChanh_Main) gồm một quầy và một con phố dài 500 m.",
        "Thực đơn chỉ gồm các món chủ quán đã duyệt: trà Olong các vị và bánh lăn nướng Truyền Thống.",
        "Không có chơi mạng, không có cửa hàng trực tuyến hay thanh toán thật.",
    ])

    # ---------------- chương 2
    h1("CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ")
    h2("2.1. Game mô phỏng quản lý")
    para("Game mô phỏng quản lý đặt người chơi vào vai người vận hành một cơ sở kinh doanh. Thể loại này thường có hai vòng lặp. Vòng lặp ngắn diễn ra trong một ca làm việc: nhận yêu cầu, xử lý và giao kết quả trước khi hết thời gian. Vòng lặp dài nối các ca với nhau: tiền kiếm được dùng để mua nguyên liệu và nâng cấp, giúp ca sau phục vụ được nhiều hơn. Trạm Chanh áp dụng đúng hai vòng lặp này: một đêm bán hàng là vòng ngắn, chuỗi nhiều đêm với tiền, sao và nâng cấp là vòng dài.")
    h2("2.2. Công nghệ sử dụng")
    h3("2.2.1. Unity 6 và ngôn ngữ C#")
    para("Unity là công cụ phát triển game đa nền tảng, cung cấp trình soạn cảnh, hệ thống thành phần (GameObject và Component), vật lý, hoạt ảnh, âm thanh và hệ thống hạt. Mã game viết bằng C#. Dự án dùng Unity 6 bản 6000.6.0f1.")
    h3("2.2.2. Universal Render Pipeline (URP)")
    para("URP là đường ống dựng hình có thể lập trình của Unity, cân bằng giữa chất lượng và hiệu năng. Dự án dùng URP với khử răng cưa MSAA, bóng mềm, che sáng môi trường SSAO và hậu kỳ (Bloom, Tonemapping, Color Adjustments, Vignette), tỉ lệ 1 đơn vị Unity bằng 1 mét.")
    h3("2.2.3. Input System")
    para("Gói Input System cho phép khai báo hành động (di chuyển, tương tác, tạm dừng) tách khỏi phím cụ thể. Nhờ vậy game có thể cho người chơi đổi phím và test có thể giả lập đầu vào.")
    h3("2.2.4. UI Toolkit")
    para("UI Toolkit dựng giao diện theo mô hình cây phần tử, tương tự HTML và CSS. Toàn bộ giao diện của game (HUD, khung nhập đơn, menu tạm dừng, tổng kết ngày, nhà cung cấp) dựng bằng UI Toolkit, có thao tác kéo thả thẻ vào giỏ mua.")
    h3("2.2.5. Unity Test Framework")
    para("Unity Test Framework dựa trên NUnit, chạy test ở hai chế độ: EditMode (không cần bấm Play, dùng cho logic C# thuần) và PlayMode (chạy trong cảnh thật). Dự án có " + str(stat["test_files"]) + " file test.")
    h3("2.2.6. Git và Git LFS")
    para("Mã nguồn được quản lý bằng Git trên GitHub. Các tệp nhị phân lớn như mô hình 3D, ảnh và âm thanh đi qua Git LFS để kho mã gọn. Mỗi phần việc làm trên nhánh riêng và được rà soát trước khi gộp.")
    h2("2.3. Nội dung học phần được áp dụng")
    para("Bảng dưới đây đối chiếu từng bài của học phần với phần tương ứng trong mã nguồn.")
    table(["Bài", "Nội dung", "Nơi thể hiện trong mã"], LESSONS, [1.8, 6.0, 7.2], "Đối chiếu nội dung học phần với mã nguồn")

    # ---------------- chương 3
    h1("CHƯƠNG 3. PHÂN TÍCH VÀ THIẾT KẾ GAME")
    h2("3.1. Phân tích yêu cầu")
    h3("3.1.1. Yêu cầu chức năng")
    bullets([
        "Người chơi di chuyển, nhìn quanh, đổi góc nhìn thứ nhất và thứ ba.",
        "Nhận đơn tại bàn hoặc tại điểm đỗ xe máy, nhập đơn và gửi vào quầy.",
        "Pha trà và làm bánh theo từng bước, đặt món đã xong lên quầy giao, giao đúng bàn.",
        "Hiển thị thẻ đơn, thanh kiên nhẫn, tiền, kho nguyên liệu, giờ trong đêm và số sao.",
        "Tổng kết cuối ngày, màn nhà cung cấp để mua nguyên liệu và nâng cấp, chọn độ khó.",
        "Tạm dừng, chỉnh âm lượng và tốc độ chuột, lưu cài đặt.",
    ])
    h3("3.1.2. Yêu cầu phi chức năng")
    bullets([
        "Giao diện tiếng Việt, chữ rõ trên nền tối của phố đêm.",
        "Logic có thể kiểm thử tự động mà không cần mở cảnh.",
        "Thực đơn, giá và chữ hiển thị nằm trong dữ liệu để đổi mà không sửa mã.",
        "Mô hình nhẹ (dưới 50.000 tam giác mỗi mô hình) để giữ hiệu năng.",
        "Tài sản lấy từ bên ngoài chỉ dùng giấy phép CC0 hoặc CC-BY và được ghi nguồn.",
    ])
    h2("3.2. Thiết kế gameplay")
    h3("3.2.1. Vòng chơi một đêm")
    para("Một đêm gồm sáu bước:")
    bullets([
        "Nhận đơn: đi tới bàn có khách chờ hoặc xe máy đỗ lề đường, nhìn vào đó và bấm E. Cửa sổ gọi món mở ra, nhập đơn rồi gửi tới quầy.",
        "Làm món: lấy túi trà, thêm thạch, đá, lắc, lau túi; hoặc đổ bột, nướng, lật, cắt, phết sốt, cuộn, gói bánh.",
        "Đặt món đã xong lên quầy giao.",
        "Giao: cầm món từ quầy, mang tới đúng bàn và bấm E. Giao nhầm bàn sẽ bị từ chối.",
        "Giao từng phần: đơn có cả nước và bánh có thể giao nước trước; đơn chỉ tính tiền khi giao đủ.",
        "Hết đêm lúc 24:00: bảng tổng kết ngày, rồi màn nhà cung cấp để mua nguyên liệu và nâng cấp.",
    ])
    figure("12_hud_dem_choi.png")
    figure("13_nhap_don.png")
    h3("3.2.2. Điều khiển")
    table(["Phím", "Việc"], KEYS, [4.5, 10.5], "Các phím điều khiển")
    h3("3.2.3. Thực đơn và tiến trình sao")
    para("Uy tín tính bằng điểm, 100 điểm bằng một sao, tối đa 5 sao. Phục vụ tốt tăng điểm, khách bỏ đi làm giảm điểm. Càng nhiều sao càng mở thêm vị trà. Món cơ bản là Trà Olong - Chanh tươi; các vị khác có tên và giá riêng nhưng được pha ở cùng một trạm. Trên thẻ đơn, bánh hiện với tên ngắn \"Lăn Truyền Thống\".")
    table(["Mở khóa", "Món", "Giá"], MENU, [2.5, 9.0, 3.5], "Thực đơn và mức sao mở khóa", center_cols=(0, 2))
    h3("3.2.4. Tiền, giá bán và chất lượng")
    para("Giá mỗi món lấy từ thực đơn. Chất lượng món chia ba bậc (Kém, Tốt, Hoàn hảo) và ảnh hưởng tới số tiền nhận. Phục vụ nhanh, khi khách còn nhiều kiên nhẫn, được cộng thêm tiền. Số tiền được làm tròn tới 500đ.")
    h3("3.2.5. Kho nguyên liệu và nhà cung cấp")
    para("Đá, thạch, bột và giấy gói có sức chứa giới hạn. Hết nguyên liệu thì khách đang chờ món đó bỏ đi. Cuối ngày người chơi vào màn nhà cung cấp: mua nguyên liệu theo gói 10 (đá 5.000đ, thạch 10.000đ, bột bánh 20.000đ, giấy gói 5.000đ), mua nâng cấp bằng nút Mua hoặc kéo thẻ vào giỏ mua, chọn độ khó và xem trước đêm sau (sự kiện, mục tiêu, món sắp mở). Đá tan hết qua đêm nên đầu mỗi đêm kho đá về 0 và phải mua đá mới; thạch, bột và giấy gói thì giữ lại. Giữa đêm có thể bấm B để mua gấp 5 đơn vị của thứ đang thiếu nhất, giá gấp đôi.")
    figure("14_nha_cung_cap.png")
    h3("3.2.6. Nâng cấp")
    table(["Nâng cấp", "Tác dụng", "Cần", "Giá"], UPGRADES, [3.6, 7.0, 1.8, 2.6], "Các nâng cấp của quầy", center_cols=(2,))
    h3("3.2.7. Khách hàng")
    para("Mỗi khách thuộc một loại, quyết định độ kiên nhẫn và mức trả. Thanh kiên nhẫn cạn thì khách bỏ đi. Nhà phê bình chỉ xuất hiện từ 3 sao.")
    table(["Loại khách", "Kiên nhẫn", "Mức trả hoặc ghi chú"], CUSTOMERS, [4.2, 3.6, 7.2], "Các loại khách")
    para("Chuỗi phục vụ: phục vụ liên tiếp các khách mà món không bị Kém và khách còn ít nhất 1/3 kiên nhẫn thì mỗi đơn sau được cộng thêm 5% giá, tối đa 25%. Một món Kém, bán chậm hoặc khách bỏ đi sẽ làm chuỗi về 0. Mỗi đêm mới tính lại từ đầu.")
    h3("3.2.8. Sự kiện đêm, mục tiêu ngày và độ khó")
    table(["Sự kiện", "Ảnh hưởng"], NIGHTS, [3.6, 11.4], "Các sự kiện đêm")
    para("Mỗi ngày có một mục tiêu số khách cần phục vụ, với tỉ lệ phục vụ tối thiểu 70%, đạt thì nhận thưởng. Có ba mức độ khó: Chill, Normal, Rush. Hình dưới là bảng tổng kết của một đêm nhóm bỏ qua bằng phím F9 khi chưa phục vụ đơn nào, nên các con số bằng 0.")
    figure("15_tong_ket_ngay.png")
    h2("3.3. Thiết kế kiến trúc")
    para("Mã được chia thành " + str(stat["asmdef"]) + " assembly (asmdef), mỗi module một assembly. Nguyên tắc chính:")
    bullets([
        "Logic nghiệp vụ viết bằng C# thuần, không phụ thuộc MonoBehaviour: dịch vụ đơn hàng, pha chế, làm bánh, giá, kho, uy tín, nâng cấp, kéo thả, AI động vật. Nhờ vậy test được bằng NUnit mà không cần bấm Play.",
        "Các phần giao tiếp qua bus sự kiện (IEventBus) với sự kiện dạng readonly struct, và đồng hồ trừu tượng IGameClock (đồng hồ thật khi chạy, đồng hồ giả khi test).",
        "Lớp MonoBehaviour mỏng, chỉ nối dữ liệu với cảnh. Mọi dịch vụ được đăng ký và nối với nhau ở một chỗ: TramChanhMainBootstrap.",
        "Dữ liệu (giá, thực đơn, chữ hiển thị) nằm trong ScriptableObject và bảng chuỗi, không viết cứng.",
    ])
    para("Tài liệu kiến trúc chi tiết nằm trong kho mã: Docs/ARCHITECTURE.md, Docs/ORDER_SYSTEM.md, Docs/INTERACTION_SYSTEM.md.")

    # ---------------- chương 4
    h1("CHƯƠNG 4. XÂY DỰNG GAME VÀ KIỂM THỬ")
    h2("4.1. Cấu trúc thư mục và tổ chức mã nguồn")
    para("Toàn bộ nội dung game nằm trong thư mục Assets/TramChanh. Thư mục Scripts có " + str(stat["scripts"]) + " file C# với khoảng " + f"{stat['lines']:,}".replace(",", ".") + " dòng, chia theo module như bảng dưới. Số file được đếm trực tiếp từ kho mã.")
    table(["Module", "Số file", "Nội dung"], [(m, module_count(m), desc) for m, desc in SCRIPT_MODULES], [3.0, 2.0, 10.0],
          "Các module mã nguồn trong Assets/TramChanh/Scripts", 11, center_cols=(1,))
    h2("4.2. Đồ họa và bối cảnh phố đêm")
    para("Quầy được dựng theo ảnh quầy thật của chủ quán: bếp nướng bánh, khay thạch, giấy gói, thùng đá và quầy giao. Vật liệu dùng PBR có normal map vi chi tiết. Con phố dài 500 m có nhà phố, cây, cột đèn, xe máy và ô tô chạy trên đường.")
    figure("11_mat_quay.png")
    figure("18_pho_giua.png")
    para("Hai đầu phố có địa hình Terrain (Bài 3) dựng bằng TerrainBuilder. Mỗi đầu phố có một cổng đại lộ; dãy nhà cuối đường được để trống nên từ trong phố nhìn qua cổng thấy được địa hình phía sau. Tường biên vô hình giữ người chơi trong phạm vi con phố.")
    figure("19_dau_pho.png")
    para("Mưa, vũng nước bắn tóe và hơi nước dùng hệ thống hạt (Bài 7). Giọt mưa nhỏ, mật độ dày và được kéo dài thành vệt theo hướng rơi (Stretched Billboard) để nhìn ra mưa chứ không giống tuyết. Phím F5 bật hoặc tắt mưa để trình diễn.")
    figure("20_phuong_tien_mua.png")
    h2("4.3. Nhân vật và khách hàng")
    para("Nhân vật được dựng rig và có hoạt ảnh tư thế ngồi, đi bộ và lái xe máy. Khách ngồi ghế đẩu ở bàn nhựa bên đường; khách đi xe máy tấp vào lề để mua mang đi.")
    figure("16_khach_ngoi_ghe.png")
    figure("17_nguoi_lai_xe.png")
    h2("4.4. Giao diện người dùng")
    para("Giao diện dựng bằng UI Toolkit với bộ kiểu dùng chung (UiStyle, HudTheme): thẻ nền xanh trà, viền cam, bo góc, nút có trạng thái rê chuột. Menu tạm dừng (phím Esc) dừng thời gian trong game, có thanh trượt âm lượng (tổng, hiệu ứng, nền) và tốc độ xoay chuột với nút kéo tròn dễ bấm, cài đặt được lưu lại giữa các lần chơi. Nút Về menu chính đưa người chơi về màn hình tiêu đề; tiến trình chỉ được lưu ở cuối mỗi ngày nên rời game giữa đêm thì chơi lại đêm đó.")
    figure("21_menu_cai_dat.png", 14)
    para("Phím trình diễn F5 đến F9 (PresentationDemoHotkeys.cs) giúp bật nhanh mưa, đổi sự kiện đêm, hiện nhãn AI động vật, thử vật lý treo và rác, mở tổng kết ngày.")
    h2("4.5. Kiểm thử và đánh giá")
    para("Số liệu tĩnh được đếm trực tiếp từ mã nguồn; kết quả chạy do người chạy Unity ghi vào Docs/BaoCao/so_lieu.json. Một test có tham số (TestCase) chạy nhiều lần nên số test chạy thật có thể lớn hơn số đếm tĩnh.")
    table(["Hạng mục", "Kết quả"], [
        ("File test", str(stat["test_files"])),
        ("Số test khai báo, EditMode (đếm tĩnh)", str(stat["editmode"])),
        ("Số test khai báo, PlayMode (đếm tĩnh)", str(stat["playmode"])),
        ("Kết quả chạy EditMode trong Unity", val(d["editmode_ket_qua"])),
        ("Kết quả chạy PlayMode trong Unity", val(d["playmode_ket_qua"])),
        ("art_contract_audit.py", val(d["audit_ket_qua"])),
        ("static_preflight.py", val(d["preflight_ket_qua"])),
        ("building_cube_check.py", val(d["building_cube_ket_qua"])),
        ("Hiệu năng", val(d["fps_ghi_chu"])),
    ], [7.0, 8.0], "Kết quả kiểm thử")
    if d.get("ghi_chu_choi_thu"):
        para("Ghi chú khi chơi thử: " + str(d["ghi_chu_choi_thu"]))

    # ---------------- kết luận
    h1("KẾT LUẬN")
    h2("1. Kết quả đạt được")
    bullets([
        "Game chơi được trong cảnh chính với vòng chơi một đêm đầy đủ: nhận đơn, pha trà, làm bánh, giao món, tổng kết ngày và nhà cung cấp.",
        "Tiến trình qua nhiều đêm với tiền, kho, 6 nâng cấp, 5 mức sao mở vị trà, 5 loại khách và 6 loại sự kiện đêm.",
        "Bối cảnh phố đêm 500 m có khách ngồi bàn, khách đi xe máy, người đi đường, mưa và địa hình Terrain ở hai đầu phố.",
        "Mã nguồn chia " + str(stat["asmdef"]) + " assembly, logic tách khỏi MonoBehaviour, có bộ test EditMode và PlayMode.",
    ])
    h2("2. Hạn chế và hướng phát triển")
    bullets(LIMITS)

    h1("TÀI LIỆU THAM KHẢO")
    for i, ref in enumerate(REFERENCES):
        para("[" + str(i + 1) + "] " + ref, indent=False)

    h1("PHỤ LỤC")
    rich([("Phân công công việc", True)], indent=True)
    table(["Họ tên", "Công việc"], [(m["ho_ten"] + ("\n(" + m["vai_tro"] + ")" if m["vai_tro"] else "") + "\n" + m["mssv"],
                                     "\n".join("- " + c for c in m["cong_viec"])) for m in mem], [4.5, 10.5], "Bảng phân công công việc")
    rich([("Tài liệu trong kho mã", True)], indent=True)
    bullets(["README.md: cách chơi, mở project, kiểm tra chất lượng",
             "Docs/Design/GAMEPLAY_DESIGN.md, ROADMAP.md: thiết kế gameplay và lộ trình",
             "Docs/QA/PLAYTEST_CHECKLIST.md: danh sách kiểm tra khi chơi thử",
             "Docs/HUONG_DAN_BAO_CAO_NHOM.md: kịch bản bảo vệ, câu hỏi vấn đáp",
             "Docs/Design/COURSE_*.md: tài liệu từng bài trong học phần"])
    path = OUT / "BaoCao_TramChanh.docx"
    doc.save(path); return path


def compact_jpeg(path, width=1600, quality=85):
    """The report embeds a 1600 px JPEG copy of each screenshot so the .docx stays small; the PNG in hinh/ is the original."""
    import tempfile
    from PIL import Image
    out = Path(tempfile.gettempdir()) / "baocao_jpeg" / (Path(path).stem + ".jpg")
    out.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(path) as im:
        im = im.convert("RGB")
        if im.width > width:
            im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
        im.save(out, "JPEG", quality=quality, optimize=True)
    return out


def module_count(name):
    base = ROOT / "Assets/TramChanh/Scripts" / name
    return len(list(base.rglob("*.cs"))) if base.exists() else 0

# ------------------------------------------------------------------ PPTX
def build_pptx(stat, d):
    from pptx import Presentation
    from pptx.util import Inches, Pt, Emu
    from pptx.dml.color import RGBColor
    from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
    from pptx.enum.shapes import MSO_SHAPE
    # Light theme: warm off-white page, white cards with an orange border, dark ink text, dark-orange headings, tea-green accent.
    C = {k: RGBColor.from_string(v) for k, v in dict(bg="FBF8F1", card="FFFFFF", alt="FFF3E6", orange="F27A1A", gold="B8520A", cream="1F2A24", dim="5E6B63", dark="ECEFEA", green="2F6B4A", band="E8F1EA").items()}
    prs = Presentation(); prs.slide_width = Inches(13.333); prs.slide_height = Inches(7.5)
    blank = prs.slide_layouts[6]

    def slide(title=None, notes=None):
        s = prs.slides.add_slide(blank)
        s.background.fill.solid(); s.background.fill.fore_color.rgb = C["bg"]
        band = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, prs.slide_height - Inches(0.18), prs.slide_width, Inches(0.18)); band.fill.solid(); band.fill.fore_color.rgb = C["green"]; band.line.fill.background()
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
            s.shapes.add_picture(str(compact_jpeg(p)), Inches(x + (w - pw) / 2), Inches(y), Inches(pw), Inches(ph))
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
                cell.fill.solid(); cell.fill.fore_color.rgb = C["orange"] if r == 0 else (C["card"] if r % 2 else C["alt"])
                for p in cell.text_frame.paragraphs:
                    for run in p.runs: run.font.size = Pt(size); run.font.name = "Calibri"; run.font.bold = (r == 0); run.font.color.rgb = RGBColor(255, 255, 255) if r == 0 else C["cream"]

    # 1 title
    s = slide(notes="Giới thiệu tên game, môn học, nhóm. Một câu: đây là game mô phỏng quản lý và pha chế, người chơi tự tay làm trà và nướng bánh.")
    image(s, "20_phuong_tien_mua.png", 6.9, 1.3, 5.9, 3.5)
    text(s, "TRẠM CHANH", 0.8, 1.7, 6.2, 1.2, 60, C["gold"], bold=True)
    text(s, "Game mô phỏng quầy trà chanh và bánh lăn nướng vỉa hè trên phố đêm", 0.8, 3.0, 6.0, 1.2, 22)
    ms = members(d)
    names = ", ".join(m["ho_ten"] + (" (nhóm trưởng)" if "nhóm trưởng" in m["vai_tro"].lower() else "") for m in ms)
    text(s, ["Học phần Phát triển Ứng dụng Game Nâng cao · Unity 6 · Universal Render Pipeline", "Giảng viên hướng dẫn: " + d["giang_vien"], "Sinh viên: " + names], 0.8, 5.2, 11.8, 1.5, 15, C["dim"])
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
        b = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(2.4), Inches(1.85), Inches(1.6)); b.fill.solid(); b.fill.fore_color.rgb = C["orange"] if i < 4 else C["green"]; b.line.fill.background()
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
    table(s, ["Nâng cấp", "Giá"], [(u[0] + " (" + u[2] + "): " + u[1], u[3]) for u in UPGRADES], 7.0, 1.6, 5.8, [4.7, 1.1], 12, 0.62)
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
        r = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(0.7), Inches(y), Inches(7.2), Inches(0.8)); r.fill.solid(); r.fill.fore_color.rgb = C["band"]; r.line.color.rgb = C["green"]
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
    for (slot, cap), x in zip((("16_khach_ngoi_ghe.png", "Khách ngồi ghế đẩu ở bàn nhựa"), ("17_nguoi_lai_xe.png", "Khách lái xe máy tấp vào mua mang đi"), ("18_pho_giua.png", "Giữa con phố 500 m")), (0.5, 4.7, 8.9)):
        image(s, slot, x, 1.6, 4.1, 2.4); text(s, cap, x, 4.0, 4.1, 0.4, 13, C["dim"], align=PP_ALIGN.CENTER)
    card(s, 0.5, 4.65, 12.5, 2.2, "Con phố đêm", ["Hai đầu phố có cổng đại lộ, nhìn qua cổng thấy địa hình Terrain; tường biên giữ người chơi trong phố", "Người đi đường, xe máy, ô tô và động vật đi lại; mưa dạng vệt bật bằng F5"], 17, 15)
    # 10 lessons
    s = slide("Đối chiếu nội dung môn học", "Mỗi bài có phần tương ứng trong mã; nêu tên file khi hội đồng hỏi.")
    table(s, ["Bài", "Nội dung", "Trong mã"], LESSONS, 0.7, 1.6, 12.0, [1.2, 5.2, 5.6], 13, 0.7)
    # 11 QA
    s = slide("Kiểm thử và chất lượng", "Số tĩnh đếm từ mã. Kết quả chạy thật do người chạy Unity điền vào so_lieu.json; nếu ô nào ghi 'chưa chạy' thì nói thẳng là chưa chạy.")
    table(s, ["Hạng mục", "Kết quả"], [("Test khai báo EditMode (đếm tĩnh)", stat["editmode"]), ("Test khai báo PlayMode (đếm tĩnh)", stat["playmode"]), ("Chạy EditMode trong Unity", val(d["editmode_ket_qua"])), ("Chạy PlayMode trong Unity", val(d["playmode_ket_qua"])), ("art_contract_audit.py", val(d["audit_ket_qua"])), ("static_preflight.py", val(d["preflight_ket_qua"])), ("building_cube_check.py", val(d["building_cube_ket_qua"])), ("Hiệu năng", "khoảng 383 khung/giây trong Unity Editor (1920x1080, Ultra); chưa đo bản build")], 0.7, 1.6, 12.0, [5.0, 7.0], 15, 0.55)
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
    card(s, 6.8, 1.6, 5.9, 4.6, "Còn cần làm thêm", ["Đo hiệu năng trên bản build (hiện mới đo trong Unity Editor)", "Bóng đèn tròn ở quầy bị bloom làm trắng ở góc nhìn gần", "Chơi thử nhiều đêm liên tục để chỉnh nhịp khách"], 18, 15)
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
