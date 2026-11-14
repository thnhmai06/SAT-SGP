# Chạy chương trình

Trang này hướng dẫn cài các công cụ ngoài, build và chạy `sgp`. Thiết kế của ba solver nằm ở [solution.md](solution.md),
ý nghĩa các số in ra nằm ở [metric.md](metric.md).

## Yêu cầu

Chương trình chạy trên Linux, vì bộ đo bộ nhớ đọc `/proc`. Cần .NET SDK 10. Ba solver dùng ba công cụ khác nhau, và
solver nào thiếu công cụ thì kết thúc ở trạng thái `ERROR` với thông báo nói rõ thiếu gì.

| Solver | Công cụ                                                              | Cách chương trình tìm                                                                                                |
|--------|----------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| `sat`  | Kissat 4.0.4                                                         | Biến môi trường `SGP_KISSAT`, mặc định tên `kissat` trên `PATH`                                                      |
| `cp`   | IBM ILOG CPLEX Optimization Studio 22.2 (chương trình `cpoptimizer`) | Biến môi trường `SGP_CPOPTIMIZER`, mặc định `/opt/ibm/ILOG/CPLEX_Studio222/cpoptimizer/bin/x86-64_linux/cpoptimizer` |
| `ilp`  | Gurobi 13.0.3                                                        | Gói NuGet `Gurobi.Optimizer`, đã gồm thư viện native cho Linux                                                       |

Gurobi cần license. Đặt file `gurobi.lic` ở thư mục home hoặc trỏ biến `GRB_LICENSE_FILE` tới nó. Giấy phép học thuật
loại WLS cần kết nối mạng khi khởi động. CP Optimizer là bản đầy đủ, không giới hạn số biến.

Kissat có sẵn trong kho gói của nhiều bản phân phối Linux.

## Chạy một instance

Instance viết là `g-p-w`: g nhóm, mỗi nhóm p người, chơi w tuần. Lệnh sau giải 4-3-5 bằng cả ba solver với giới hạn 60
giây mỗi solver:

```sh
dotnet run -c Release --project src/SGP -- solve 4 3 5 --timeout 60
```

Thêm tên solver (`cp`, `ilp`, `sat`) sau ba số để chỉ chạy các solver đó. Trong lúc chạy, một khung cố định ở cuối
terminal cho biết instance, solver đang chạy, thời gian đã trôi qua và các dòng cuối trong log của solver (Kissat, CP
Optimizer hoặc Gurobi). Khi chạy xong, chương trình xóa khung và in bảng kết quả; nếu một solver tìm ra lịch, lịch
được in ngay dưới bảng. Khi đầu ra được chuyển hướng vào file, khung không hiện và chỉ có kết quả. Giới hạn
`--timeout 0` nghĩa là không giới hạn. Các cột thời gian là CPU time ([metric.md](metric.md)).

Thay ba số bằng đường dẫn tới một file, mỗi dòng một instance dạng `g-p-w`, để giải lần lượt từng instance. File
`data/paper-66.txt` chứa 66 instance của Bảng 10 trong bài báo của Kieu, Nguyen và To:

```sh
dotnet run -c Release --project src/SGP -- solve data/paper-66.txt sat --timeout 900
```

Chạy `sgp` không tham số trong terminal sẽ mở form nhập tương tác.

## Quét cả lưới

Lệnh `capacity` tìm số tuần lớn nhất mỗi solver giải được cho từng cặp nhóm và cỡ nhóm, và ghi báo cáo vào thư mục đầu
ra:

```sh
dotnet run -c Release --project src/SGP -- capacity capacity-results --timeout 60
```

Khi `--parallel` là 1, lệnh này cũng hiện khung theo dõi như `solve`, và in một dòng kết quả sau mỗi lần chạy. Log đầy
đủ của mỗi lần chạy được giữ ở file `.log` trong thư mục `runs`. Chạy lại đúng lệnh đó sẽ tiếp tục từ chỗ dừng, miễn là
cấu hình giống hệt lần đầu. Mặc định chạy từng lần một. Tăng
`--parallel` làm các lần chạy tranh nhau CPU và bộ nhớ, nên các số đo thời gian sẽ lệch, và chương trình cảnh báo như
vậy khi bạn dùng nó. Các file báo cáo được mô tả ở [metric.md](metric.md).

## Chạy test

```sh
dotnet test --solution SAT-SGP.slnx
```

Test của từng solver bỏ qua (skip) khi công cụ ngoài của nó không có trên máy. Một số test giải instance thật nên mất
vài chục giây.
