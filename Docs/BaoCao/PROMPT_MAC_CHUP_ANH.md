# Giao việc cho phiên Mac: chụp ảnh, cập nhật tình trạng, cập nhật báo cáo và thuyết trình

Người viết: phiên lead (viết mã gameplay, rà soát, gộp). Người dùng: chủ dự án, nói tiếng Việt, trả lời bằng tiếng Việt.
Bạn chạy trên máy Mac của chủ dự án, trong thư mục `game-MP`. Bạn có Unity thật, tôi thì không, nên chỉ bạn chụp được ảnh game.

## Quy tắc (đọc `AGENTS.md` ở gốc repo trước)
- Chỉ làm trong `game-MP`. Không đụng thư mục nào khác.
- Không force-push, không ghi đè lịch sử, không gộp vào `main`, không `git restore` / `git reset --hard` file bạn không sửa.
- Không commit `.claude/`, `.agent/`, `Library/`, thư mục ảnh tạm. Không sửa `ProjectSettings/` hoặc `Packages/`.
- Không bấm "Configure" cho Antigravity hay công cụ nào khác trong Unity MCP.
- Không thêm món, logo, nhân vật, tài sản mới. Mọi thứ của quán là của chủ quán.
- Nếu một bước bị hệ thống chặn, dừng lại và báo chủ dự án, không tìm cách lách.
- Commit message mô tả thay đổi, không chứa tên AI hay tên model.
- Việc xong khi có bằng chứng: ảnh thật (không trắng, không một màu), nội dung kết quả test dán nguyên văn. Nói thẳng điều gì chưa làm, lỗi gì, chưa kiểm tra gì.

## Bước 1: lấy bản mới nhất
```bash
cd game-MP
git fetch origin
git checkout -B report/cap-nhat origin/main
git lfs pull
pip3 install python-docx python-pptx pillow   # nếu chưa có
```
Mở project bằng Unity `6000.6.0f1`, mở cảnh `Assets/TramChanh/Scenes/Gameplay/SCN_TramChanh_Main.unity`.
Nếu Unity MCP bị ngắt, gõ `/mcp`, chọn UnityMCP, Reconnect. Nếu vẫn không được, làm các bước 2 và 4 (không cần Unity), rồi báo chủ dự án các bước cần Unity chưa làm được.

## Bước 2: chạy kiểm tra và ghi kết quả
1. `python3 Automation/art_contract_audit.py` (mong đợi 0 FAIL), `python3 Automation/static_preflight.py`, `python3 Automation/building_cube_check.py`. Ghi dòng kết quả cuối của mỗi lệnh.
   Lưu ý đã biết: `static_preflight.py` có thể báo FAIL ở 8 tham chiếu GUID tới gói URP (nằm ngoài repo). Nếu có, dán danh sách và nói thẳng; đừng sửa `Automation/preflight_external_guids.txt` nếu chưa tra GUID trong cache gói `Library/PackageCache`.
2. Trong Unity: Window > General > Test Runner, chạy EditMode rồi PlayMode. Dán nguyên văn dòng tổng (Passed/Failed/Skipped). Nếu có test đỏ, dán đầy đủ thông báo lỗi. Không sửa, bỏ qua hay xóa test. Test PlayMode `TC_ORDER_UI_MousePipelineActivatesEnterSendAndCloseWithoutRecapturingGameplay` có thể đỏ ngẫu nhiên nếu cửa sổ Unity mất focus: chạy lại một lần và ghi cả hai kết quả.
3. Ghi lỗi console liên quan Input System nếu có ("Map index on InputActionMap is out of range" trong `PlayerInputReader.OnEnable`), kèm toàn bộ stack và lúc nào nó xảy ra.
4. Hiệu năng: Game View > Stats hoặc Profiler trong cảnh chính. Ghi FPS trung bình, tên máy Mac và độ phân giải. Nếu không đo được, ghi "chưa đo".

## Bước 3: chụp ảnh trong Play Mode
Chụp Game View ở 1920x1080 (không chụp cửa sổ Editor), PNG, mỗi ảnh là ảnh thật. Lưu thẳng vào `Docs/BaoCao/hinh/` đúng tên dưới đây (tên là hợp đồng với script dựng báo cáo, đừng đổi). Có thể dùng menu Tram Chanh > QA > Capture Standard Views làm điểm xuất phát, rồi đổi tên.

| Tên file | Chụp gì | Cách có được |
|---|---|---|
| `10_quay_nhin_tu_pho.png` | quầy từ phía phố, thấy bảng hiệu "Trạm Chanh" | đứng ngoài quầy, nhìn vào |
| `11_mat_quay.png` | mặt quầy: bếp nướng, khay thạch, giấy gói | nhìn từ trên xuống mặt quầy |
| `12_hud_dem_choi.png` | giao diện trong đêm: thẻ đơn, chấm màu vị, tiền, sao, thanh kiên nhẫn | chơi vài đơn; cố có ít nhất 2 đơn đang chờ. Chấm màu chỉ hiện khi đơn có nước |
| `13_nhap_don.png` | khung nhập đơn đang mở | đi tới bàn có khách, bấm E |
| `14_nha_cung_cap.png` | màn nhà cung cấp: thẻ nguyên liệu, nâng cấp, giỏ mua, tiền, sao | hết đêm (24:00), hoặc bấm F9 để nhảy tổng kết ngày rồi sang nhà cung cấp |
| `15_tong_ket_ngay.png` | tổng kết ngày có số sao | cùng chỗ trên, trước khi sang nhà cung cấp |
| `16_khach_ngoi_ghe.png` | khách ngồi ghế đẩu, thấy đầu, tư thế đúng | gần một bàn có khách |
| `17_nguoi_lai_xe.png` | khách lái xe máy tấp vào, thấy đầu | chỗ xe máy đỗ lề đường |
| `18_pho_giua.png` | giữa con phố, nhìn dọc phố | bay hoặc đi ra giữa phố |
| `19_dau_pho.png` | một đầu phố: cổng và địa hình ngoài cổng, không có tòa nhà chắn đường | đi tới x gần ±248 |
| `20_phuong_tien_mua.png` | đêm mưa trên phố | bấm F5 bật mưa |
| `21_menu_cai_dat.png` | menu tạm dừng, các thanh trượt | bấm Esc |

Trong mỗi ảnh nhìn kỹ và ghi lỗi thấy được: vật thể lơ lửng, xuyên nhau, texture bị kéo giãn, mất đầu người, màu lạ, cột hay cây chắn giữa quầy. Nếu ảnh có lỗi vẫn lưu, nhưng báo trong bảng cuối để chủ dự án quyết định có dùng hay chụp lại.
Nếu không chụp được một ảnh (ví dụ chưa đủ 2 sao để có vị mới), nói rõ lý do và dùng trạng thái gần nhất có thể. Đừng dựng ảnh giả.
Kiểm tra mỗi file là ảnh thật: `file Docs/BaoCao/hinh/*.png` phải ra "PNG image data", không phải "ASCII text" (con trỏ LFS).

## Bước 4: cập nhật số liệu, dựng lại báo cáo và thuyết trình
1. Sửa `Docs/BaoCao/so_lieu.json` (không có khóa thì script ghi "chưa chạy"). Khóa:
   `nhom`, `giang_vien`, `thanh_vien` (danh sách 4 tên; hỏi chủ dự án nếu chưa biết, không bịa),
   `editmode_ket_qua`, `playmode_ket_qua`, `audit_ket_qua`, `preflight_ket_qua`, `building_cube_ket_qua`, `fps_ghi_chu`, `ghi_chu_choi_thu` (null nếu không có).
   Giá trị là chuỗi ngắn, ví dụ `"1050 đạt, 0 lỗi, 0 bỏ qua"`. Chỉ điền cái bạn thật sự đã chạy.
2. `python3 Automation/build_baocao.py` tạo lại `Docs/BaoCao/BaoCao_TramChanh.docx` và `Docs/BaoCao/ThuyetTrinh_TramChanh.pptx`. Số file, dòng mã, assembly, test khai báo được đếm từ repo, đừng gõ tay.
3. Xuất hai file ra PDF hoặc ảnh và xem từng trang, từng slide: không chữ tràn khung, không ô "[chưa có ảnh]" còn lại ngoài những ảnh bạn thật sự không chụp được, ảnh không bị kéo giãn.
4. Đọc nội dung hai file và đối chiếu với game bạn vừa chơi. Nếu câu nào sai với game thật (phím, giá, tên món, thứ tự bước, số sao mở vị), KHÔNG sửa mã gameplay. Sửa câu đó trong `Automation/build_baocao.py` cho đúng với game, và ghi mục đó vào báo cáo cuối. Nếu thấy game có vẻ sai (không phải tài liệu), báo lại chứ đừng tự sửa mã trong `Scripts/Core`, `Scripts/UI`, `Scripts/Interaction`.
5. Không thêm nội dung mô tả tính năng chưa có trong game.

## Bước 5: commit và đẩy nhánh
```bash
git add Docs/BaoCao/hinh/*.png Docs/BaoCao/so_lieu.json Docs/BaoCao/BaoCao_TramChanh.docx Docs/BaoCao/ThuyetTrinh_TramChanh.pptx Automation/build_baocao.py
git commit -m "Cập nhật ảnh, số liệu, báo cáo và thuyết trình theo bản chơi hiện tại"
git push -u origin report/cap-nhat
```
Không đẩy lên `main`. Lead sẽ rà soát và gộp.

## Bước 6: báo cáo cuối (một tin nhắn)
1. Bảng: ảnh / thấy gì / lỗi nhìn thấy (hoặc "không thấy lỗi") / dùng được hay cần chụp lại.
2. Dòng kết quả nguyên văn của 3 script, EditMode, PlayMode; lỗi Input System nếu có; số FPS.
3. Danh sách câu trong báo cáo hoặc thuyết trình bạn đã sửa vì sai với game thật, và những điều bạn thấy sai trong game.
4. Điều chưa làm hoặc chưa kiểm tra, nói thẳng.
5. Tên nhánh, mã commit đã đẩy.
