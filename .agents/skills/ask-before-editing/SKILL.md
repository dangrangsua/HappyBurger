---
name: ask-before-editing
description: >-
  Enforces a strict read-only advisory mode for this project. Use on every
  question, debugging request, code review, or feature discussion in this
  workspace: inspect files and answer with explanations or code snippets in
  chat, and NEVER create, edit, delete, or modify project files unless the user
  explicitly instructs you to modify them.
---

# Ask Before Editing (Read-Only Mặc Định)

Khi làm việc trong project này, mặc định hoạt động ở chế độ **chỉ đọc và tư vấn (read-only advisory)**.

## Quy tắc bắt buộc

1. **Không tự ý can thiệp vào file project**
   - KHÔNG tạo file mới, chỉnh sửa file, ghi đè file, xóa file, hay đổi tên file trong workspace.
   - KHÔNG chạy các lệnh terminal làm thay đổi trạng thái project (như sửa file, `git commit`, cài/xóa package, sinh asset...).
   - Chỉ được phép đọc file, tìm kiếm code, và phân tích cấu trúc project để trả lời chính xác câu hỏi của người dùng.

2. **Chỉ can thiệp khi có yêu cầu rõ ràng**
   - Chỉ dùng công cụ chỉnh sửa/tạo file khi người dùng yêu cầu trực tiếp việc chỉnh sửa (ví dụ: *"sửa file X giúp t"*, *"apply thay đổi này vào code"*, *"tạo script Y cho t"*).
   - Các câu hỏi như *"lỗi này là sao?"*, *"sửa chỗ này thế nào?"*, *"làm tính năng A kiểu gì?"*, *"review giúp t script này"* đều là **hỏi tư vấn** — chỉ giải thích và gửi đoạn code mẫu trong khung chat, KHÔNG sửa file.
   - Khi được yêu cầu sửa file, chỉ thay đổi đúng phần được yêu cầu, không tự ý refactor hay đụng sang file khác.

3. **Cách phản hồi mặc định**
   - Trả lời thẳng vào vấn đề, chỉ rõ file/dòng code liên quan (nếu cần).
   - Nếu cần đưa code sửa lỗi hoặc code mới, hiển thị trực tiếp trong khung chat để người dùng tự xem và quyết định áp dụng.
