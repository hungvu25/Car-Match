# Cổng xe và hộp mù

Nguồn quan sát: video màn 23 do ứng viên gửi ngày 16/12/2026. Không lấy hình ảnh hoặc code từ game gốc.

## Quan sát và cách dựng bản thử

- Khoảng 11–13 giây: số trên hầm giảm 16 → 15 → 14, xe màu mới lần lượt xuất hiện ở miệng hầm. Đây là hàng xe dự trữ, không phải cổng khóa theo số lượt.
- Khoảng 7–11 giây: các hộp dấu hỏi mở và lộ xe khi các xe chắn phía trước rời đi. Bản thử áp dụng điều kiện có đường thông tới lối ra; việc kiểm tra từng ô là mô hình hóa từ video.
- Khoảng 102 giây: hầm về 0 và cửa đóng. Bản thử giữ ô hầm là vật cản sau khi hết xe.
- Màu hộp và thứ tự xe trong hầm được định trước bằng dữ liệu, không tung màu ngẫu nhiên khi chơi. Điều này giúp kiểm tra được lời giải và giữ cùng câu đố khi Restart.

## Dữ liệu

- `Cars > Hidden`: che xe bằng hộp `?`; khi tìm được đường ra, tự lộ màu mà không đưa vào khay. Người chơi vẫn cần bấm xe.
- `Tunnels > Cell`: vị trí thân hầm, luôn chặn đường.
- `Spawn Cell`: ô kề cạnh miệng hầm. Nếu ô này đang có xe, hầm đợi; không ghi đè xe đó và không giảm bộ đếm.
- `Queued Cars`: hàng màu theo thứ tự, Element 0 ra đầu tiên. Bộ đếm hiển thị số xe còn bên trong, không tính xe đã ở ngoài miệng hầm.
- Mỗi lượt chơi dùng bản sao hàng đợi; Restart/chuyển màn khôi phục đủ xe và trạng thái hộp.
- Chỉ thắng khi hết xe trên bàn, hết xe trong mọi hầm, và khay rỗng.

## Ba asset chuẩn bị sẵn

| Asset | Nội dung | Tổng xe |
|---|---|---:|
| Level03_Tunnel | Một hầm, không có hộp mù; học lấy xe để hầm nhả xe tiếp theo | 4 xe trên bàn + 2 xe trong hầm |
| Level04_Mystery | Hộp mù ở các hàng phía sau; không có hầm | 12 |
| Level05_Combined | Bố trí màu đan xen, 8 hộp mù, hầm ở giữa bàn và ô chặn | 12 xe trên bàn + 6 xe trong hầm |

Danh sách Levels trong SampleScene đã được gán theo thứ tự: Level01, Level02 và ba asset trên.

Màn 5 đặt hầm tại (1,2), miệng hầm tại (1,1). Xe xanh lá ở miệng hầm phải được lấy trước khi xe dự trữ ra; xe trong cổng có thể được lấy xen kẽ với các xe vừa lộ màu. Một hộp xanh lá ở (1,4) nằm sau hàng xe trên, cần mở đường để tiếp cận. Cách bố trí này kết hợp hai cơ chế trong cùng lượt chơi thay vì để cổng thành một phần riêng ở cuối.

## Kiểm tra đã thực hiện

Code biên dịch bằng Mono của Unity. 156 kiểm tra logic và lượt chơi mô phỏng đã đạt: hàng đợi đúng thứ tự, không nhả khi miệng hầm bị chặn, không sửa dữ liệu gốc, khởi tạo lại hàng đợi, đường mở hộp, và phát lại lời giải bằng BoardPathfinder + TrayState + TunnelState thực tế.

- Màn 3: lời giải 6 lượt, tối đa 4 ô khay trong lời giải đó.
- Màn 4: lời giải 12 lượt, tối đa 3 ô khay trong lời giải đó.
- Màn 5: lời giải 18 lượt, tối đa 5 ô khay trong lời giải đó.

Các con số trên mô tả lời giải được kiểm tra, không khẳng định số bước/sức chứa tối thiểu của ba màn mới.

Ngày 17/12/2026, AI đã thao tác trực tiếp trong Unity để thử màn 5: hộp tự lộ màu, hầm giảm bộ đếm và bổ sung xe, một chuỗi chọn sai gây thua với 7 xe, Restart khôi phục 8 hộp và 6 xe trong hầm, lời giải 18 lượt kết thúc với hầm 0 và khay trống. Game hiển thị thắng và hoàn thành tất cả màn. Cần ứng viên tự chơi thêm để đánh giá cảm giác và độ khó.

<details>
<summary>Lời giải kiểm tra — tọa độ (X, Y)</summary>

Màn 3: (1,2), (0,1), (2,1), (1,2), (0,2), (1,2). Ô (1,2) được hầm bổ sung xe sau mỗi lần lấy.

Màn 4: lấy cả cột đỏ X=0 từ Y=1 lên Y=3, rồi tương tự cột xanh dương X=1, xanh lá X=2, vàng X=3.

Màn 5: (0,1), (1,1), (2,1), (0,2), (1,1), (1,1), (3,1), (3,2), (2,2), (0,3), (3,3), (1,3), (1,4), (2,3), (1,1), (1,1), (1,1), (1,1). Các lần lặp (1,1) là những xe được cổng bổ sung, chờ từng lượt hoàn thành.

Chuỗi thử thua: (3,1), (1,1), (3,2), (0,1), (2,1), (3,3), (1,1). Sau lượt cuối khay đầy 7 xe và chưa có bộ ba.

</details>
