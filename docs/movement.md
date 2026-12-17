# Bấm liên tiếp và chuyển động xe

## Thay đổi theo phản hồi người làm bài

Bản đầu dùng một cờ `moving` khóa cả bàn cho tới khi xe vào khay và hiệu ứng ghép hoàn tất. Người làm bài so với game gốc và chỉ ra rằng cần chọn được xe phía sau ngay khi xe trước nhường đường.

Hiện mỗi xe có hành trình riêng. Chọn xe hợp lệ sẽ giữ một chỗ trong khay và cập nhật bàn ngay, để nhận lượt bấm tiếp theo. Các xe nối đuôi theo ô đường, nhường nhau ở chỗ giao nhau; xe mới ra từ cổng cũng tham gia cơ chế này. Hộp mù lộ màu sau khi có đường thông theo trạng thái bàn mới.

## Luật khay khi nhiều xe cùng chạy

- `TransitTray` giữ tối đa 7 chỗ, tính cả xe đang đi. Chạm cùng một xe nhiều lần không tạo thêm xe.
- Xe có đường ngắn hơn có thể tới trước, nhưng luật ghép và thua luôn được xử lý theo thứ tự người chơi chọn.
- Đủ ba cùng màu thì chạy hiệu ứng gom, xóa, dồn khay. Ba chỗ đó được mở lại khi hiệu ứng xóa xong.
- Xe thứ 7 tạo bộ ba vẫn được ghép trước khi xét thua; không nhận thêm xe thứ 8 để cứu một khay đã đầy.
- Chưa báo thắng khi còn xe đang chạy, còn hộp hoặc còn xe trong cổng.
- Restart và chuyển màn hủy mọi hành trình, hàng chờ đường và chỗ giữ trong khay của lượt cũ.

## Chuyển động

Xe tăng tốc khi bắt đầu, quay theo hướng đi, đi theo đường cong ngắn vào khay và giảm tốc khi đỗ. Việc dồn khay dùng chuyển động có gia tốc/giảm tốc; hiệu ứng ghép được rút ngắn. Giới hạn nhận xe chỉ áp dụng khi đã giữ đủ chỗ hoặc xe đang ra khỏi cổng, thay vì khóa toàn bộ bàn.

## Kiểm tra

- Biên dịch code thành công bằng Mono của Unity.
- 2.166 kiểm tra logic đạt: nhận nhiều lượt trước khi xe tới, thứ tự đến đảo lộn, bộ ba không liền nhau, lượt 7 tạo bộ ba, giữ chỗ/giải phóng chỗ, đường nối đuôi và 100 thứ tự đến ngẫu nhiên.
- Trong Unity, chạy **Car Match → Run movement smoke tests (Play mode)** khi đang Play. Công cụ chỉ dành cho Editor và không được đưa vào bản build.
- Kết quả đã đạt 21 kiểm tra trên coroutine thật: chọn cả ba xe màn 1 trước lượt đến đầu tiên; thắng màn 5 bằng 18 lượt nhanh với tối đa 5 lượt đang chờ; thua đúng 7 xe; Restart và chuyển màn khi xe đang đi; khôi phục hộp và hàng xe trong cổng.
- Kết quả lần chạy gần nhất nằm ở `Logs/MovementSmokeTests.log` (thư mục Logs không đưa vào repo).

Đây là kiểm tra hành vi trong Unity Editor, không phải phép đo FPS hoặc xác nhận hiệu năng trên điện thoại. Người làm bài cần chơi thử nhịp bấm để đánh giá cảm giác điều khiển.
