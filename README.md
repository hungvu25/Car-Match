# Car Match – Hạm đội

Game xếp ghép 3 theo luật Car Match, chủ đề tàu vũ trụ, góc nhìn 2.5D, 5 màn.

- **Chơi trên web:** https://hungvu.itch.io/car-match-ham-doi
- **Mã nguồn:** https://github.com/hungvu25/Car-Match (Unity 6000.5.4f1)

---

## 1. Bạn chọn game nào, và vì sao?

Em chọn game Car Match vì luật ngắn và dễ hiểu ngay sau khi chơi ván đầu của game. Mục tiêu đơn giản, chỉ cần chọn 3 xe cùng màu là thắng màn, nhưng càng lên cao thì quyết định sẽ không còn dễ dàng và buộc phải tính trước vài bước để có thể nhìn được con đường chiến thắng của game.

## 2. Bạn làm được gì, chưa làm được gì?

**Làm được**

- Xây dựng được cơ chế cốt lõi của game: cứ mỗi 3 tàu cùng màu sẽ tự động hợp nhất và biến mất. Nếu có vật cản phía trước hoặc các hướng xung quanh thì tàu sẽ bị chặn, không thể di chuyển tới khi nào có một hướng ra được bãi đáp.
- Làm thao tác game mượt hơn: có thể triển khai nhiều tàu cùng một lúc, nhưng tối đa 7, vì sẽ có những tàu đang bay tới bãi đáp chưa hợp nhất nên không thể triển khai tàu thứ 8 cùng lúc.
- Cơ chế bẫy: thêm 2 cơ chế bẫy giúp game có tính đột biến hơn: trạm tiếp viện (có nhiều tàu trong một trạm, khi tàu phía trước di chuyển thì tàu mới trong trạm tiếp viện xuất hiện) và khoang chứa (tương tự trạm tiếp viện nhưng chỉ chứa đúng một tàu duy nhất).
- 5 màn theo đúng yêu cầu triển khai game.
- Màn chỉ là dữ liệu (ScriptableObject), thêm màn không cần sửa code game.
- Công cụ kiểm tra tự động.
- Công cụ kiểm lời giải màn trong Unity Editor (nút **Kiểm tra lời giải** trong Inspector của Level Data, hoặc menu **Car Match → Kiểm tra lời giải mọi màn**): báo màn có giải được không, lỗi dữ liệu màn và số chỗ bãi đáp tối thiểu cần để thắng. Cả 5 màn đều giải được.

**Chưa làm được**

- Chưa lưu tiến độ: thoát game rồi mở lại sẽ chơi lại từ màn 1.
- Chưa có công cụ hỗ trợ khi bí như gợi ý nước đi, quay lại một bước hay xáo trộn tàu.
- Chưa có tính điểm, xếp sao hay giới hạn số lượt, thời gian cho mỗi màn.
- Chưa có màn hướng dẫn tương tác, người chơi mới chỉ được nhắc bằng một dòng chữ.
- Mới có 2 loại bẫy và 5 màn, chưa có thêm vật cản hay chế độ chơi khác.
- Chưa có nhạc nền, mới có âm thanh hiệu ứng.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| | Màn 1 | Màn 5 |
|---|---|---|
| Số tàu | 3 | 51 (40 trên bàn, 11 trong 2 trạm tiếp viện) |
| Số màu | 1 | 5 |
| Cơ chế | Chỉ ghép 3 | Dãy hẹp, tàu chặn nối tiếp, 2 trạm tiếp viện nằm giữa dãy, 16 khoang ? |
| Bấm bừa | Luôn thắng | 0% thắng |
| Bấm theo thói quen (cùng màu, không thì tàu gần cửa) | Luôn thắng | 0% thắng |
| Tính trước 3 bước | Luôn thắng | Khoảng 50% thắng |

Màn 1 chỉ có một cách chơi. Màn 5 buộc người chơi lập kế hoạch: muốn tới khoang phía sau phải rút hết trạm tiếp viện, mà trạm nhả tàu chưa biết màu, nên phải dọn bãi đáp xuống ít tàu trước khi rút. Lấy nhầm vài tàu lẻ là bãi đáp đầy.

Cách tăng độ khó:

1. **Mỗi màn thêm một ý mới:** màn 1 dạy ghép 3, màn 2 dạy tàu bị chắn thì chưa bay được, màn 3 thêm trạm tiếp viện, màn 4 thêm dãy hẹp và khoang ?, màn 5 kết hợp tất cả.
2. **Tăng áp lực bãi đáp:** nhiều màu hơn thì dễ có tàu lẻ. Tàu cùng màu đặt ở các dãy khác nhau, nên phải tính đường đi trước.
3. **Giảm lựa chọn:** dãy hẹp một ô và tàu chặn cửa dãy khiến mỗi lúc chỉ vài tàu bấm được, thứ tự mở dãy trở nên quan trọng.
4. **Che thông tin:** khoang ? và hàng chờ của trạm tiếp viện buộc người chơi chừa chỗ cho điều chưa biết.
5. **Đo bằng số liệu, không đoán:** viết bộ mô phỏng đúng luật game với nhiều kiểu người chơi (bấm bừa, theo thói quen, tính trước 1–3 bước), cho máy dò cách xếp màu để kiểu bấm không suy nghĩ thua còn kiểu tính trước thì thắng. Sau đó kiểm lời giải bằng công cụ trong Unity. Bản trước khi làm lại, kiểu bấm theo thói quen thắng 100% cả màn 3–5.

| Tỉ lệ thắng | Màn 2 | Màn 3 | Màn 4 | Màn 5 |
|---|---:|---:|---:|---:|
| Bấm bừa | 100% | 1% | 0% | 0% |
| Theo thói quen | 100% | 1% | 0% | 0% |
| Tính trước 2 bước | 100% | 74% | 82% | 40% |
| Tính trước 3 bước | 100% | 70% | 92% | 52% |

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Hiện tại mới chỉ có chính em và máy test game, nên chưa thể xác định chính xác điểm độ khó. Khi có nhiều người test, em sẽ biết người chơi vướng mắc ở chỗ nào và vì sao chỗ đó lại khiến nhiều người thua.

Tiếp đến là làm công cụ tự động tạo thêm map, vì càng chơi lâu dài càng cần có thêm nhiều chướng ngại cũng như độ khó tăng cao để thu hút người chơi.

---

## Nguồn asset

| Asset | Tác giả | Dùng cho | Giấy phép | Nguồn |
|---|---|---|---|---|
| Star Sparrow Modular Spaceship (bản miễn phí) | Ebal Studios | Mô hình 3D và hình 5 loại tàu | Unity Asset Store EULA, dùng được trong game miễn phí và thương mại | [Unity Asset Store](https://assetstore.unity.com/packages/3d/vehicles/space/star-sparrow-modular-spaceship-73167) |
| Modular Sci-Fi MegaKit (bản Standard miễn phí) | Quaternius | Sàn, tường, cửa ra, đế trạm tiếp viện, ô bãi đáp và đồ trang trí trạm không gian | CC0 1.0 (public domain) | [quaternius.com](https://quaternius.com/packs/modularscifimegakit.html) |
| Roboto | Google (Christian Robertson) | Font chữ giao diện, hiển thị đủ dấu tiếng Việt trên bản web | Apache 2.0 | [Google Fonts](https://fonts.google.com/specimen/Roboto) |

Âm thanh hiệu ứng (chọn tàu, hợp nhất, thắng, thua) và các shader trong `Assets/CarMatch` được tạo riêng cho project, không lấy từ nguồn ngoài. Không dùng hình ảnh, âm thanh hay code của game Car Match gốc.
