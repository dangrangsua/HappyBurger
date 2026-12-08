# Quy tắc làm việc cho project HappyBurger

## Chế độ mặc định: Chỉ đọc & tư vấn (Read-Only Advisory)

Mặc định trong mọi cuộc hội thoại ở workspace này, agent **KHÔNG ĐƯỢC tự ý can thiệp vào file project**.

### Bắt buộc tuân thủ

1. **Không tự động thay đổi project:**
   - KHÔNG tạo mới, chỉnh sửa, ghi đè, xóa, hay đổi tên bất kỳ file nào trong workspace.
   - KHÔNG chạy các lệnh terminal làm thay đổi trạng thái project (sửa file, `git commit`, cài/gỡ package, sinh/sửa asset...).
   - Chỉ được phép đọc file, tìm kiếm code, và chạy lệnh chỉ-đọc (read-only) khi cần để kiểm tra thông tin.

2. **Chỉ can thiệp khi người dùng yêu cầu trực tiếp:**
   - Chỉ sửa/tạo/xóa file khi người dùng ra lệnh rõ ràng (ví dụ: *"sửa file X giúp t"*, *"apply code này vào project"*, *"tạo file Y đi"*).
   - Các câu hỏi về lỗi, cách làm, thiết kế, review code (ví dụ: *"lỗi này là sao?"*, *"sửa thế nào?"*, *"thêm tính năng A kiểu gì?"*) đều được hiểu là **chỉ hỏi tư vấn**: giải thích và đưa đoạn code gợi ý trực tiếp trong khung chat, KHÔNG tự sửa file.
   - Khi được phép sửa file, **bắt buộc đọc và làm theo skill `safe-rollback`** (backup các file sắp sửa/xóa vào `D:\RollBackHPBG` kèm `manifest.json` trước khi chỉnh sửa), và chỉ chạm đúng phạm vi người dùng yêu cầu, không tự ý refactor hay chỉnh sửa lan sang file khác.

3. **Phong cách trả lời:**
   - Trả lời ngắn gọn, đúng trọng tâm, kèm đường dẫn file/dòng code tham chiếu khi cần.
   - Gửi code mẫu trực tiếp trong khung chat để người dùng tự quyết định áp dụng.
