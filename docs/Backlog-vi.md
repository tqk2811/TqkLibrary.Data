# Backlog TqkLibrary.Data

Việc còn treo / nên làm. Mục `[Cao]` xếp đầu. Xử lý xong thì xoá mục trong cùng commit với bản sửa.

### [Vừa] Static ctor ép `ExcelPackage.LicenseContext = Commercial` cho toàn process

- **Vấn đề**: thư viện tự đặt license EPPlus là Commercial trong static ctor của `BaseExcelService`, ghi đè lựa chọn của app dùng thư viện.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:20-23`.
- **Vì sao**: app không có license thương mại vẫn bị khai báo Commercial (vấn đề tuân thủ license); nên để app tự đặt.
- **Ngày ghi**: 2026-11-30

### [Thấp] `GetDatasAsync` không truyền `CancellationToken` vào phần đọc

- **Vấn đề**: token chỉ dùng cho `LockAsync`, `_GetDatas<T>` không nhận token.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:282-289`.
- **Vì sao**: đọc file lớn không huỷ được.
- **Ngày ghi**: 2026-11-30

### [Vừa] Vòng đọc/append quét tới `Rows.EndRow` (dòng tối đa của sheet)

- **Vấn đề**: `ExcelWorksheet.Rows` phủ cả sheet nên `Rows.EndRow` là dòng tối đa (1.048.576), không phải dòng cuối có dữ liệu. Mục cũ "bỏ dòng cuối" là sai: đã kiểm bằng test `GetDatasAsync_ReadsLastRow`/`GetNextDataAsync_ReadsLastRow` (đều xanh trên code cũ). Vấn đề thật là mỗi lần đọc/append không có `StopAtEmptyLine` sẽ quét ~1 triệu dòng.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs` (`_GetDatas`, vòng tìm dòng trống trong `_AppendNewDatasAsync`); `TqkLibrary.Data.Excel/ExcelServiceReadLine.cs:48`.
- **Vì sao**: chậm rõ rệt (vài giây/lần đọc). Nên giới hạn bằng `excelWorksheet.Dimension?.End.Row` (null khi sheet rỗng); append thì dòng trống đầu tiên sau `Dimension.End.Row`.
- **Ngày ghi**: 2026-11-30 (cập nhật 2026-12-06)

### [Thấp] `SaveJsonData.Data` nạp lười không khoá trọn

- **Vấn đề**: getter `Data` kiểm `_data is null` rồi gọi `Load()` ngoài lock; `Load()`/`Load(T)` chỉ khoá phần đọc file, phần gán dữ liệu mặc định nằm ngoài lock.
- **Vị trí**: `TqkLibrary.Data.Json/SaveJsonData.cs:33-41`, `:165-186`.
- **Vì sao**: hai thread đọc `Data` lần đầu cùng lúc có thể nhận hai instance khác nhau (một bản bị mất thay đổi). Sửa cần quyết định có khoá trong các hàm `virtual` `Load` hay không (lớp con override).
- **Ngày ghi**: 2026-12-06

### [Thấp] `SaveJsonDataAutoBackup` nuốt im lỗi ghi backup

- **Vấn đề**: `catch { }` khi ghi file backup trong handler `OnSaved`.
- **Vị trí**: `TqkLibrary.Data.Json/SaveJsonDataAutoBackup.cs` (`SaveJsonDataAutoBackup_OnSaved`).
- **Vì sao**: đĩa đầy/thiếu quyền thì backup ngừng mà không ai biết. Có thể báo qua `OnSaveError` hoặc event riêng (đổi hành vi công khai, cần user chọn).
- **Ngày ghi**: 2026-12-06
