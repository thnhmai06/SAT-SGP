# Giải Social Golfer Problem bằng SAT, CP và ILP

## Tóm tắt

Không có solver nào tốt nhất cho mọi instance của Social Golfer Problem (SGP). Dự án vì vậy giải cùng một bài toán bằng
ba solver thuộc ba hướng khác nhau, và để mỗi solver tự làm hết phần việc: không có bước tiền kiểm, không dựng lịch bằng
công thức, không có tìm kiếm cục bộ chạy trước. Một lịch hay một kết luận vô nghiệm chỉ được tính là của solver khi
chính solver đó đưa ra.

| Hướng | Công cụ               | Mô hình                                 | Điểm cốt lõi                                                          |
|-------|-----------------------|-----------------------------------------|-----------------------------------------------------------------------|
| SAT   | Kissat, kèm drat-trim | Biến nhóm và biến cuộc gặp              | Kết luận vô nghiệm luôn đi kèm proof đã kiểm chứng                    |
| CP    | IBM CP Optimizer      | Mỗi người một biến nhóm cho mỗi tuần    | Chiến lược search tĩnh theo tuần rồi theo người                       |
| ILP   | Gurobi                | Biến cặp chung nhóm, không có nhãn nhóm | Bản phạt tối thiểu số lần gặp lặp, nên hết giờ vẫn có lịch gần hợp lệ |

Cả ba dùng chung một nền: tuần 1 cố định, cùng bộ quy tắc phá đối xứng và cùng một checker độc lập kiểm lịch đầu ra. Mỗi
solver chỉ có một cấu hình. Các chi tiết còn có thể chọn khác đi (quy tắc phá đối xứng nào bật, cách mã hóa bộ đếm,
chiến lược search, tham số Gurobi) đều được chốt bằng thử nghiệm, và lý do nằm ngay ở mục của solver đó. Kết quả so sánh
ba solver nằm ở mục 6.

Trên bộ 10 instance dùng để chọn cấu hình (giới hạn 40 giây), CP giải được 9, SAT giải được 7 và ILP giải được 5. Mỗi hướng giữ một thế mạnh riêng: CP tìm lịch nhanh nhất, SAT là hướng duy nhất chứng minh được 5-4-6 vô nghiệm và kết luận vô nghiệm của nó luôn kèm proof đã kiểm chứng, còn ILP chậm hơn nhiều nhưng trả được lịch gần hợp lệ khi hết giờ.

## 1. Bài toán

Có n = g × p người chơi golf. Mỗi tuần họ chia thành g nhóm, mỗi nhóm p người. Hai người đã chung nhóm một lần thì không
được chung nhóm lần nữa. Instance được viết là g-p-w, với w là số tuần.

Một lịch hợp lệ thỏa ba điều kiện:

1. Mỗi người thuộc đúng một nhóm trong mỗi tuần.
2. Mỗi nhóm có đúng p người.
3. Mỗi cặp người chung nhóm tối đa một lần trong toàn bộ lịch.

Bài có hai phiên bản. Với g-p-w cố định, bài khả thi hỏi có lịch không và nếu có thì tìm một lịch. Với g-p cố định, bài
tối ưu tìm w lớn nhất. Dự án giải bài khả thi; bài tối ưu được làm bằng cách giải lần lượt nhiều giá trị w (lệnh
`capacity`, xem [metric.md](metric.md)).

### Ví dụ nhỏ nhất: 2-2-3

Bốn người, hai nhóm đôi, ba tuần:

| Tuần | Nhóm 1 | Nhóm 2 | Cặp mới gặp |
|------|--------|--------|-------------|
| 1    | 1, 2   | 3, 4   | 12, 34      |
| 2    | 1, 3   | 2, 4   | 13, 24      |
| 3    | 1, 4   | 2, 3   | 14, 23      |

Sau ba tuần, cả 6 cặp đều đã gặp đúng một lần. Tuần thứ tư là không thể: người 1 đã gặp hết 2, 3, 4.

### Cận đếm: vì sao có giới hạn số tuần

Mỗi tuần, mỗi người gặp p − 1 người mới, và chỉ có n − 1 người khác để gặp. Vậy w (p − 1) ≤ n − 1.

Ví dụ bài gốc 8-4 (32 người, nhóm 4): mỗi tuần mỗi người gặp 3 người mới, có 31 người để gặp, nên tối đa 10 tuần.

Phần còn thừa gọi là độ dư d = (n − 1) − w (p − 1): số người mà mỗi người sẽ không bao giờ gặp. Với 8-4-10 thì d = 31 −
30 = 1. Với 2-2-3 thì d = 0: mọi cặp phải gặp đúng một lần. Instance có d = 0 là instance chặt nhất, và các mô hình tận
dụng điều đó (mục 3.1, 4.2, 5.1).

Một vế khác của cận: khi w ≥ 2 và p > g thì không có lịch. Nhóm {1, 2, 3} của tuần 1 phải tách ra ba nhóm khác nhau ở
tuần 2, nhưng ví dụ 2-3-2 chỉ có hai nhóm. Cả hai cận này không được kiểm riêng trước khi gọi solver; mô hình của mỗi
solver tự suy ra chúng.

### Ký hiệu

Tài liệu đánh số người, nhóm và tuần từ 1. Mã nguồn đánh số từ 0, và tuần 1 của tài liệu là tuần 0 trong mã.

| Ký hiệu       | Ý nghĩa                                                      |
|---------------|--------------------------------------------------------------|
| i, j ∈ {1..n} | người; khi nói về cặp thì quy ước i < j                      |
| k ∈ {1..g}    | nhóm                                                         |
| t ∈ {1..w}    | tuần                                                         |
| B_k           | nhóm k của tuần 1 sau khi cố định: {(k−1)p+1, …, kp}         |
| d             | độ dư, (n − 1) − w(p − 1)                                    |
| A             | người đầu của các nhóm B_1..B_p: {1, p+1, 2p+1, …, (p−1)p+1} |

## 2. Nền chung

Ba solver dùng chung cách đặt bài toán, bộ phá đối xứng và checker. Điều này giữ cho việc so sánh công bằng, và tránh
viết lại cùng một việc ba lần.

### 2.1. Phá đối xứng: năm quy tắc

Một lịch có rất nhiều bản sao: đổi tên người, đổi nhãn nhóm hoặc đổi thứ tự tuần đều cho một lịch khác về hình thức
nhưng giống về bản chất. Khi chứng minh vô nghiệm, solver phải loại từng bản sao một. Phá đối xứng là thêm ràng buộc để
chỉ còn lại một đại diện.

Ví dụ xuyên suốt là 3-3-4: 9 người, nhóm 3, bốn tuần.

Quy tắc 1 cố định tuần 1. Đổi tên người thì lịch không đổi về bản chất, nên tuần 1 luôn là {1,2,3} {4,5,6} {7,8,9}. Hệ
quả là các cặp cùng nhóm ở tuần 1 (1-2, 4-6, ...) bị cấm gặp lại ở mọi tuần sau.

Quy tắc 2 cố định nhãn nhóm. Số hiệu nhóm chỉ là cái tên, hoán đổi chúng không làm lịch khác đi. Người 1, 2, 3 đã chung
nhóm ở tuần 1 nên từ tuần 2 họ luôn ở ba nhóm khác nhau. Ta đặt người i vào nhóm i (với i ≤ min (g, p)), và nhãn "nhóm
1, 2, 3" không còn hoán đổi được.

Quy tắc 3 cố định nhóm 1 của tuần 2. Ở tuần 2, người 1 phải đi với một người từ {4,5,6} và một người từ {7,8,9}. Trong
mỗi nhóm của tuần 1, ba người đổi tên cho nhau mà tuần 1 vẫn giữ nguyên. Vậy luôn đổi tên được để hai người đó là 4 và
7. Nhóm 1 của tuần 2 luôn là {1, 4, 7} thay vì một trong 9 khả năng. Tổng quát, nhóm 1 tuần 2 bằng A.

Quy tắc 4 sắp các nhóm tự do. Quy tắc 2 chỉ cố định nhãn của p nhóm đầu. Khi g > p, các nhóm còn lại vẫn đổi nhãn được.
Ví dụ 6-3 (18 người): nhóm 1, 2, 3 đã cố định, còn nhóm 4, 5, 6 thì chưa. Cùng một tuần có thể viết là nhóm 4 = {5, 10,
15}, nhóm 5 = {6, 11, 13}, nhóm 6 = {4, 12, 17}, hoặc xếp lại thành nhóm 4 = {4, 12, 17}, nhóm 5 = {5, 10, 15}, nhóm 6 =
{6, 11, 13}. Quy tắc giữ cách viết thứ hai: các nhóm p+1..g sắp theo người nhỏ nhất. Mỗi tuần có (g − p)! cách viết, nên
quy tắc loại ((g − p)!)^ (w−1) bản sao. Phần lớn instance khó đều có g > p (8-4, 6-3, 7-3, 9-3, 10-3), nên quy tắc này
có tác dụng đúng chỗ cần. Với g − p < 2 nó không đổi gì.

Quy tắc 5 sắp các tuần. Sau bốn quy tắc trên, tuần 3 đến w vẫn đổi chỗ cho nhau được. Gọi a_t là bạn cùng nhóm có số nhỏ
nhất (lớn hơn p) của người 1 ở tuần t. Người 1 không gặp ai hai lần nên các a_t đôi một khác nhau, và ta ép a_2 <
a_3 < … < a_w. Với 3-3-4, nếu tuần 3 người 1 đi với {1, 6, 8} và tuần 4 đi với {1, 5, 9} thì a_3 = 6 và a_4 = 5 là sai
thứ tự; đổi chỗ hai tuần là xong. Quy tắc 3 đặt a_2 = p+1, giá trị nhỏ nhất có thể, nên hai quy tắc dùng chung được.

Quy tắc 5 khác bốn quy tắc đầu ở chỗ nó có hai mặt. Nó cắt rất nhiều bản sao nên giúp chứng minh vô nghiệm, nhưng cũng
xóa những lịch mà chiến lược tìm kiếm lẽ ra gặp sớm nên có thể làm chậm việc tìm lịch. Vì thế quy tắc 5 là quy tắc duy
nhất mà mỗi solver phải quyết định riêng, ở mục của mình.

### 2.2. Các quy tắc không làm mất nghiệm

Số lịch còn lại sau phá đối xứng được đếm đầy đủ trên các instance nhỏ. Cột đầu chỉ dùng quy tắc 1 và 2, mỗi cột sau
thêm một quy tắc vào cột đầu, và cột cuối dùng cả năm quy tắc. Mọi cấu hình đều giữ ít nhất một lịch.

| Instance | Quy tắc 1, 2 | + sắp nhóm tự do | + sắp tuần | + cố định nhóm 1 tuần 2 | Cả năm |
|----------|--------------|------------------|------------|-------------------------|--------|
| 4-2-4    | 219 648      | 27 456           | 36 608     | 36 608                  | 2 288  |
| 3-3-4    | 72           | 72               | 12         | 8                       | 4      |
| 4-3-4    | 106 272      | 106 272          | 17 712     | 3 936                   | 1 968  |
| 4-4-3    | 331 776      | 331 776          | 165 888    | 5 184                   | 5 184  |

Bảng gốc do một script Python đếm bằng tìm kiếm DFS. Test của dự án tái hiện hai dòng: bộ mệnh đề SAT với bốn quy tắc
đầu có đúng 8 nghiệm trên 3-3-4 và 3 936 nghiệm trên 4-3-4, và với cả năm quy tắc có đúng 4 và 1 968. Đếm bằng cách liệt
kê mọi nghiệm của công thức rồi chiếu lên biến nhóm.

Sắp nhóm tự do chỉ có tác dụng khi g − p ≥ 2, đúng như lý thuyết: 4-3 và 4-4 không đổi.

Cũng trong script ban đầu, trên ca vô nghiệm 4-3-5, cả năm quy tắc giảm số nút tìm kiếm từ 7 432 520 xuống 143 594,
khoảng 50 lần. Nhưng trên 6-2-11 (có lịch), tìm kiếm DFS cố định thứ tự ra lịch sau 506 nút khi không sắp tuần, và quá
30 triệu nút vẫn chưa ra khi có sắp tuần. Đây là lý do quy tắc 5 cần được đo lại trên từng solver thật, thay vì suy ra
từ một thuật toán tìm kiếm đơn giản.

### 2.3. Xử lý một instance

Mỗi instance đi qua các bước: dựng mô hình, gọi solver, giải mã, kiểm bằng checker độc lập, lưu kết quả. Checker kiểm
lại ba điều kiện trên lịch đầu ra và không dùng lại mã mô hình. Thời gian dựng mô hình được báo riêng với thời gian
giải, và giới hạn thời gian áp cho cả hai cộng lại.

Một solver trả về một trong ba kết luận. Có lịch (SAT) là kết luận chỉ được tính khi lịch qua checker. Vô nghiệm (UNSAT)
là kết luận của solver. Chưa kết luận (TIMEOUT) không có nghĩa là vô nghiệm. Ngoài kết luận, solver có thể kèm theo một
lịch gần hợp lệ mà nó tìm được dù không đủ để kết luận; mục 5.2 nói về trường hợp này. Chương trình ghi thêm các trạng
thái lỗi, ví dụ lịch sai luật hay kết luận vô nghiệm trái với một solver khác đã tìm ra lịch; chúng được liệt kê
ở [metric.md](metric.md).

### 2.4. Giao thức đo

Mọi so sánh dùng cùng giới hạn thời gian, cùng số luồng (một luồng) và cùng một máy. Số đo của nhiều máy hay của lần
chạy thử không được gộp với số đo chính thức. Phiên bản công cụ được ghi lại cùng kết quả: Kissat 4.0.4, drat-trim ở
commit `2e3b2dc`, IBM CP Optimizer 22.2, Gurobi 13.0.3. Các chỉ số và cách tính của chúng nằm ở [metric.md](metric.md).

Với một luồng và tham số cố định, cả ba solver chạy theo thuật toán xác định, nên lặp lại một lần chạy chủ yếu đo độ
nhiễu của máy. Hai lần chạy CP với chiến lược tĩnh trên 7-3-9 mất 15,9 giây mỗi lần, lệch nhau chưa đến 1%. Gurobi là
ngoại lệ về mặt ngữ nghĩa: kết quả đổi theo tham số hạt giống, nên mục 5.4 thử ba hạt giống. Các thử nghiệm so sánh cấu
hình ở các mục sau chạy mỗi cấu hình một lần trên mỗi instance, tuần tự, trên máy không chạy việc gì khác.

## 3. Hướng SAT

SAT là hướng chính để chứng minh vô nghiệm. Solver CDCL (Kissat) vừa mạnh, vừa xuất được proof DRAT để kiểm chứng độc
lập. Mục tiêu của mô hình là một công thức CNF gọn và lan truyền mạnh.

### 3.1. Mô hình

Mô hình có hai họ biến, đều chỉ sinh cho tuần 2 trở đi vì tuần 1 đã cố định. G[i,k,t] đúng khi người i ở nhóm k trong
tuần t. M[i,j,t] đúng khi người i và j chung nhóm trong tuần t, và chỉ sinh cho các cặp chưa chung nhóm ở tuần 1.

| Ràng buộc                         | Cách mã hóa                                                                                                 |
|-----------------------------------|-------------------------------------------------------------------------------------------------------------|
| Mỗi người đúng một nhóm mỗi tuần  | Một mệnh đề "ít nhất một" và một ràng buộc "nhiều nhất một"                                                 |
| Mỗi nhóm tối đa p người           | Bộ đếm "tối đa p" trên cột G[·,k,t]                                                                         |
| Chung nhóm khi và chỉ khi M đúng  | ¬G[i,k,t] ∨ ¬G[j,k,t] ∨ M[i,j,t], cùng hai mệnh đề chiều ngược ¬M[i,j,t] ∨ ¬G[i,k,t] ∨ G[j,k,t] và đối xứng |
| Mỗi cặp gặp tối đa một lần        | "Nhiều nhất một" trên M[i,j,2..w]                                                                           |
| Cặp đã gặp ở tuần 1 không gặp lại | ¬G[i,k,t] ∨ ¬G[j,k,t] cho mọi nhóm k                                                                        |
| Mỗi tuần gặp đúng p − 1 người     | Tổng M[i,·,t] = p − 1 (dư thừa, giúp suy luận)                                                              |
| Gặp đúng một lần khi độ dư bằng 0 | M[i,j,2] ∨ … ∨ M[i,j,w] cho mọi cặp chưa gặp ở tuần 1                                                       |

Ràng buộc "nhiều nhất một" viết thành từng cặp mệnh đề khi có tối đa 6 phần tử, và dùng bộ đếm tuần tự (sequential
counter) khi nhiều hơn. Các bộ đếm "tối đa p" và "đúng p − 1" cũng dùng bộ đếm tuần tự.

Chỉ cần "tối đa p" cho nhóm, vì có g·p người, g nhóm, và mỗi nhóm tối đa p thì nhóm nào cũng đủ đúng p. Ví dụ 3-3: 9
người vào 3 nhóm, nhóm nào thiếu thì nhóm khác phải vượt 3.

Biến M có mặt để câu "mỗi cặp gặp tối đa một lần" ngắn gọn. Không có M, cấm cặp 1-5 gặp hai lần phải viết một mệnh đề
cho mỗi cặp tuần và mỗi cặp nhóm. Có M, chỉ cần nói M[1,5,·] đúng tối đa một lần. Với 9-9-10, phần này giảm từ khoảng
11,8 triệu mệnh đề xuống khoảng 0,44 triệu.

M phải được định nghĩa hai chiều. Nếu chỉ có chiều "chung nhóm thì M đúng", solver có thể bật M tùy ý, và các ràng buộc
đếm trên M (hai dòng cuối của bảng) trở nên sai.

Ràng buộc "gặp đúng một lần" cần thiết khi độ dư bằng 0. Ở 3-3-4, mỗi người có 8 người khác và gặp 2 × 4 = 8 lượt, không
thừa chỗ nào, nên mọi cặp phải gặp đúng một lần. Khi solver đã gán xong tuần 2 và 3 mà cặp 1-9 chưa gặp, mệnh đề này ép
ngay 1 và 9 chung nhóm ở tuần 4, thay vì chờ bộ đếm nhóm tràn. Các instance có độ dư bằng 0 gồm p-p- (p+1), 5-3-7,
7-3-10, 9-3-13 và ca vô nghiệm nổi tiếng 6-6-7.

### 3.2. Phá đối xứng bằng mệnh đề

| Quy tắc (mục 2.1)     | Mệnh đề                                                                                                               |
|-----------------------|-----------------------------------------------------------------------------------------------------------------------|
| Cố định tuần 1        | Không cần biến; thay bằng ràng buộc "cặp đã gặp ở tuần 1"                                                             |
| Cố định nhãn nhóm     | Mệnh đề đơn G[i,i,t] với i ≤ min(g, p)                                                                                |
| Cố định nhóm 1 tuần 2 | Mệnh đề đơn: G[j,1,2] đúng với j ∈ A, sai với j khác                                                                  |
| Sắp nhóm tự do        | ¬G[j,k,t] với k > p và j < k; và ¬G[j,k+1,t] ∨ G[1,k,t] ∨ … ∨ G[j−1,k,t]                                              |
| Sắp tuần              | Mọi bạn j > p của người 1 ở tuần t+1 đòi một bạn nhỏ hơn (và > p) ở tuần t: ¬G[j,1,t+1] ∨ G[p+1,1,t] ∨ … ∨ G[j−1,1,t] |

Ví dụ cho dòng "sắp nhóm tự do" với 6-3: người 4 không thể ở nhóm 5 hay 6, vì nếu vậy nhóm 4 không còn ai nhỏ hơn 4 để
đứng đầu.

### 3.3. Các quyết định về cấu hình

Mỗi quyết định dưới đây được chốt bằng cách chạy các ứng viên trên cùng bộ 10 instance (4-3-5, 5-3-7, 6-3-7, 6-3-8,
5-4-6, 7-3-9, 5-5-6, 8-3-9, 4-4-5, 6-4-6), mỗi cấu hình một lần, giới hạn 40 giây, tuần tự trên một máy không chạy việc
khác (mục 6.1). Bộ này gồm cả ca vô nghiệm lẫn ca có lịch, độ dư từ 0 đến 5.

#### Có bật quy tắc 5 không

Quy tắc 5 cắt nhiều bản sao nhất, nhưng cũng xóa bớt những lịch mà Kissat có thể gặp sớm, nên chưa rõ nó giúp hay hại.
Vì vậy ta chạy bộ 10 instance với quy tắc 5 bật và tắt. Kết quả cho thấy hai cấu hình hòa nhau ở 7 trên 10 ca nhưng mỗi
bên thắng một ca khác: tắt giải được 6-3-8 trong 12,2 giây (bật thì hết giờ), còn bật chứng minh được 5-4-6 vô nghiệm
trong 36,4 giây (tắt thì hết giờ). Ở các ca còn lại hai bên ngang nhau, và bật chậm hơn chút ở ca có lịch (6-3-7: 0,6
giây so với 0,3 giây). Hai ca khác nhau đó có cùng độ dư 1, nên độ dư không cho biết nên bật hay tắt. SAT là hướng chứng
minh vô nghiệm, nên ta chốt bật quy tắc 5 và để CP lo việc tìm lịch.

#### Mã hóa bộ đếm

Các ràng buộc "tối đa p" và "đúng p − 1" cần bộ đếm, và các mã hóa phổ biến khác nhau về số biến và sức lan truyền. Ta
thử ba mã hóa là bộ đếm tuần tự (sequential counter), totalizer và mạng sắp xếp (sorting network), với quy tắc 5 tắt. Bộ
đếm tuần tự giải 7 trên 10 ca, hai mã hóa còn lại giải 6 trên 10 vì cùng mất 6-3-8, còn các ca khác thì thời gian chênh
nhau dưới 0,3 giây. Ta chốt bộ đếm tuần tự.

#### Phá đối xứng tự động

Các quy tắc 2 đến 5 do ta viết tay, nên có thể còn đối xứng bị sót mà một công cụ tự động tìm được. Ta thử BreakID 3.1.3
(bản dựng sẵn) trên công thức chỉ giữ tuần 1 cố định, để BreakID tự viết phần còn lại. Công cụ chạy đúng trên một bài
pigeonhole thử (7 phép đối xứng, thêm 79 mệnh đề), nhưng trên công thức SGP nó báo 0 phép đối xứng và không thêm mệnh đề
nào, ở cả 4-3-5 (4 392 biến) lẫn 6-3-8 (31 113 biến). Kết quả là công thức gần như không phá đối xứng: giải được 5 trên
10 ca, so với 7 trên 10 của luật viết tay, và hết giờ ngay ở 4-3-5 mà luật viết tay giải trong 0,1 giây. Ta giữ luật
viết tay. Nguyên nhân BreakID không thấy đối xứng chưa được kiểm; một giả thuyết là mã hóa bộ đếm tuần tự che mất chúng.

#### Có kiểm proof không

Kissat xuất được proof DRAT, nhưng một kết luận vô nghiệm chỉ tin được sau khi proof được kiểm. Cái giá là thời gian ghi
proof và thời gian chạy drat-trim. Ta đo cả hai trên công thức của chương trình, một lần chạy mỗi ô.

| Instance | Kissat không ghi proof | Kissat có ghi proof | Kích thước proof | drat-trim kiểm |
| --- | --- | --- | --- | --- |
| 4-3-5 (vô nghiệm) | 0,05 giây | 0,05 giây | 0,1 MB | 0,05 giây |
| 5-4-6 (vô nghiệm) | 14,4 giây | 16,2 giây | 45,5 MB | 21,3 giây |
| 6-3-8 (có lịch) | 13,5 giây | 11,6 giây | 37,2 MB | không cần |

Ghi proof gần như không làm Kissat chậm đi; phần đắt là kiểm. Ở 5-4-6, kiểm đưa tổng thời gian từ 14,4 lên 37,5 giây,
gấp 2,6 lần. Ta chốt luôn kiểm: `SatSolver` chỉ trả kết luận vô nghiệm khi drat-trim in `s VERIFIED` trong thời gian còn
lại, còn không thì trả chưa kết luận. Cái giá phải trả là một số ca vô nghiệm sát giới hạn thời gian bị tính là hết giờ
vì phần kiểm không kịp. Proof chỉ chứng minh rằng công thức đã thêm quy tắc phá đối xứng là vô nghiệm; các quy tắc đó
đúng nhờ lập luận ở mục 2.1 và phép đếm ở mục 2.2, không nhờ proof.

## 4. Hướng CP

CP mạnh ở chỗ kiểm soát được chiến lược tìm kiếm và có các ràng buộc toàn cục lan truyền mạnh. Solver là IBM CP
Optimizer 22.2. Bản này không có API cho .NET, nên chương trình sinh mô hình thành file `.cpo` rồi chạy chương trình
`cpoptimizer` và đọc nghiệm từ đầu ra.

### 4.1. Biến

X[i,t] ∈ {1..g} là nhóm của người i ở tuần t. Mỗi biến nhận đúng một giá trị, nên "mỗi người đúng một nhóm" tự động
đúng. Tuần 1 được gán sẵn bằng hằng, và miền của các biến còn lại được thu hẹp theo phá đối xứng.

### 4.2. Ràng buộc

| Ràng buộc                         | Cách viết                                                   |
|-----------------------------------|-------------------------------------------------------------|
| Mỗi nhóm đúng p người             | Một ràng buộc `distribute` cho cả tuần                      |
| Mỗi cặp gặp tối đa một lần        | Số tuần có X[i,t] = X[j,t] tối đa 1                         |
| Người cùng nhóm tuần 1 tách ra    | `allDiff` trên X[·,t] của mỗi nhóm tuần 1, mỗi tuần t ≥ 2   |
| Gặp đúng một lần khi độ dư bằng 0 | Đổi "tối đa 1" thành "đúng 1" cho các cặp chưa gặp ở tuần 1 |

AllDifferent được dùng vì ba người của một nhóm tuần 1 phải vào ba nhóm khác nhau ở mọi tuần sau, và viết bằng một
AllDifferent thì lan truyền mạnh hơn hẳn so với các cặp ≠ rời rạc. Ví dụ 3-3, tuần 3, nhóm tuần 1 là {4,5,6}: giả sử 5
và 6 đều chỉ còn được vào nhóm 2 hoặc 3, còn 4 vẫn có thể vào nhóm 1, 2 hoặc 3. Các cặp ≠ rời rạc không suy ra được gì.
AllDifferent thấy 5 và 6 đã chiếm trọn nhóm 2 và 3, nên gán ngay 4 vào nhóm 1.

Lan truyền cũng đủ để giải hẳn những ca nhỏ. Trên 2-2-3, tuần 1 là {1,2} {3,4}, nên cặp 12 và 34 không được gặp lại. Quy
tắc 2 đặt 1 vào nhóm 1 và 2 vào nhóm 2, quy tắc 3 đặt nhóm 1 tuần 2 bằng A = {1, 3} nên 4 sang nhóm 2. Ở tuần 3, các cặp
13 và 24 đã gặp, nên 3 phải sang nhóm 2 và 4 phải sang nhóm 1. Cả lịch được xác định bằng lan truyền, không cần rẽ nhánh
lần nào.

### 4.3. Phá đối xứng

| Quy tắc (mục 2.1)     | Cách viết                                                                                                                                                                                                      |
|-----------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Cố định tuần 1        | Gán sẵn X[·,1]                                                                                                                                                                                                 |
| Cố định nhãn nhóm     | X[i,t] = i với t ≥ 2, i ≤ min(g, p)                                                                                                                                                                            |
| Cố định nhóm 1 tuần 2 | X[j,2] = 1 với j ∈ A; X[j,2] ≠ 1 với j khác                                                                                                                                                                    |
| Sắp nhóm tự do        | Các giá trị p+1..g xuất hiện lần đầu theo thứ tự tăng khi đọc người 1, 2, 3, …: thu miền X[j,t] ≤ max(p, j), và mỗi người chỉ được vào nhiều nhất một nhóm sau nhóm lớn nhất mà những người đứng trước đã dùng |
| Sắp tuần | Không dùng (mục 4.4) |

CP Optimizer không có ràng buộc thứ tự xuất hiện giá trị (value precedence) sẵn, nên quy tắc sắp nhóm tự do được viết
bằng một biến phụ cho mỗi người và mỗi tuần: nhóm lớn nhất đã dùng trong số các người đứng trước.

### 4.4. Các quyết định về cấu hình

Cách thử giống mục 3.3: bộ 10 instance, mỗi cấu hình một lần, giới hạn 40 giây, một worker, chạy tuần tự.

#### Chiến lược search

Mặc định của CP Optimizer là tìm kiếm có khởi động lại và học từ thất bại. Ta muốn biết chiến lược viết tay nào có hơn
không, nên thử năm chiến lược. Chiến lược tĩnh điền từng tuần một, mỗi lần chọn người còn ít nhóm khả dĩ nhất và đặt vào
nhóm nhỏ nhất. Ba biến thể "theo độ tự do" dùng độ tác động của biến hoặc giá trị: biến thể 1 chọn giá trị theo tác
động, biến thể 2 theo tỉ lệ thành công, biến thể 3 chọn cả biến lẫn giá trị theo tác động. Kết quả: mặc định giải 6 trên
10 ca, chiến lược tĩnh giải 9, biến thể 1 giải 6, biến thể 2 giải 7 và biến thể 3 giải 6. Chiến lược tĩnh giải thêm
6-3-8 (30,5 giây), 7-3-9 (16,7 giây) và 6-4-6 (29,6 giây), cả ba đều hết giờ ở mặc định; biến thể 2 chỉ giải thêm 7-3-9
(33,6 giây). Ca vô nghiệm 4-3-5 các cấu hình ngang nhau, 0,2 giây. Ta chốt chiến lược tĩnh.

#### Có bật quy tắc 5 không

Với CP, quy tắc 5 được thử hai lần, một lần trên mặc định và một lần trên chiến lược tĩnh. Trên mặc định, bật hay tắt
đều giải 6 trên 10 ca, và bật chỉ nhanh hơn chút ở 4-3-5 (0,1 giây so với 0,2 giây). Trên chiến lược tĩnh, bật giải 6
trên 10 ca, tắt giải 9, vì bật mất cả 6-3-8, 7-3-9 và 6-4-6. Chiến lược tĩnh đã chọn thứ tự điền sẵn, và ràng buộc thứ
tự tuần làm nó đi vào ngõ cụt sớm hơn. Ta chốt tắt quy tắc 5.

#### Biến cuộc gặp

Thiết kế ban đầu gợi ý thêm biến M[i,j,t], đúng khi X[i,t] = X[j,t], cùng ràng buộc Σ M[i,·,t] = p − 1 như ràng buộc dư
thừa. Cấu hình này giải 6 trên 10 ca, không giải thêm ca nào so với mặc định và chậm hơn ở các ca nhỏ (4-3-5: 0,7 giây
so với 0,2 giây; 8-3-9: 0,4 giây so với 0,1 giây). Ta bỏ biến cuộc gặp.

#### Biểu diễn chỉ số cặp

Biểu diễn Y[t,k,q] là người thứ q của nhóm k ở tuần t (tăng dần), với một ràng buộc `allDiff` trên mã cặp n·Y[q] + Y[q′]
của cả lịch, thay cho hàng nghìn ràng buộc tổng. Cấu hình này giải 6 trên 10 ca và chậm rõ ở các ca nhỏ (4-3-5: 1,7 giây
so với 0,2 giây; 5-3-7: 2,5 giây so với 0,1 giây). Ta giữ mô hình gán nhóm. Biểu diễn tập hợp không thử được vì CP
Optimizer không có biến tập hợp, còn biểu diễn Boolean thuần giống hướng SAT nên đã có ở mục 3.

#### Mức suy diễn

Mức suy diễn `Extended` cho `allDiff` và `distribute` lọc miền giá trị mạnh hơn mức mặc định, nên đã được thử. Kết quả
là một lần chạy kiểm tra trên ba ca (40 giây): 6-4-6 từ giải được trong 29,5 giây chuyển thành hết giờ, 8-3-9 không
đổi (0,1 giây), 5-4-6 hết giờ ở cả hai. Ta giữ mức mặc định.

## 5. Hướng ILP

ILP dùng mô hình cặp không có nhãn nhóm, kèm một bản phạt. Giá trị riêng của hướng này là lịch gần hợp lệ với số lần gặp
lặp tối thiểu. Solver là Gurobi 13.0.3, gọi qua thư viện .NET trong cùng tiến trình.

### 5.1. Mô hình cặp không nhãn nhóm

Mô hình chỉ có biến y[i,j,t] = 1 nếu i và j chung nhóm ở tuần t, cho các cặp chưa gặp ở tuần 1 và t ≥ 2. Không có biến
nào nói "người i ở nhóm số mấy".

| Ràng buộc          | Công thức                                              | Ý nghĩa                                              |
|--------------------|--------------------------------------------------------|------------------------------------------------------|
| Bậc                | tổng theo j của y[i,j,t] = p − 1                       | mỗi tuần mỗi người có đúng p − 1 bạn cùng nhóm       |
| Bắc cầu            | y[i,j,t] + y[j,k,t] − y[i,k,t] ≤ 1                     | nếu i cùng nhóm j và j cùng nhóm k thì i cùng nhóm k |
| Gặp tối đa một lần | tổng theo t của y[i,j,t] ≤ 1 (và ≥ 1 khi độ dư bằng 0) | điều kiện 3 của bài toán                             |

Ví dụ bắc cầu: nếu tuần 2 có y[1,5] = 1 và y[5,9] = 1 thì ràng buộc ép y[1,9] = 1. Ba quan hệ "chung nhóm" khép kín
thành nhóm {1,5,9}, và bậc p − 1 = 2 đảm bảo nhóm có đúng 3 người.

Bỏ nhãn nhóm là lựa chọn chính của mô hình. Mô hình có nhãn nhóm chứa (g!)^w cách đặt nhãn cho cùng một lịch, và LP
không phá được đối xứng này. Nhóm {1,5,9} ở đây không có số thứ tự, nên đối xứng nhãn biến mất ngay từ mô hình. Hai quy
tắc phá đối xứng liên quan đến nhãn (cố định nhãn nhóm, sắp nhóm tự do) vì vậy không cần. Quy tắc cố định nhóm 1 tuần 2 viết
được bằng ràng buộc tuyến tính: gán sẵn y[i,j,2] = 1 cho mọi cặp trong A. Quy tắc sắp tuần không được dùng (mục 5.4).

Số ràng buộc bắc cầu khoảng 3 × C (n,3) × (w − 1). Với 8-4-10 là khoảng 134 nghìn. Mô hình luôn thêm hết chúng ngay từ
đầu, trước khi giải (mục 5.4).

### 5.2. Bản phạt và lịch gần hợp lệ

Mô hình cho phép gặp lặp bằng một biến phạt nguyên s_ij ≥ 0 ở vế phải ràng buộc gặp, và tối thiểu tổng phạt. Mục tiêu
bằng 0 nghĩa là có lịch hợp lệ. Mục tiêu tối ưu dương, đã được Gurobi chứng minh, nghĩa là không có lịch hợp lệ. Hết giờ
mà mục tiêu còn dương thì chưa kết luận, nhưng lịch tốt nhất vẫn dùng được.

Đây là lý do chính để giữ hướng ILP: SAT và CP chỉ trả lời có hoặc không, còn ILP đưa ra được lịch tốt nhất có thể bất
cứ lúc nào. Một lịch chỉ có vài cặp gặp hai lần thường vẫn chấp nhận được cho một câu lạc bộ thật. Vì vậy hợp đồng giữa
solver và chương trình cho phép một kết luận kèm lịch gần hợp lệ, cả khi kết luận là vô nghiệm lẫn khi chưa kết luận.
Lịch đó không bao giờ được tính là lời giải, và chương trình ghi số lần gặp lặp của nó vào cột `detail`.

### 5.3. Giới hạn của LP

LP của mô hình cặp yếu: đặt mọi y = (p − 1)/ (n − p) thì mọi ràng buộc đều thỏa, miễn w không vượt cận đếm. Nghĩa là nới
lỏng LP không bao giờ chứng minh được vô nghiệm cho một instance đã nằm trong cận đếm, và mọi chứng minh phải đến từ cây
rẽ nhánh. Đây là lý do ILP được kỳ vọng thua SAT và CP ở các ca khó.

### 5.4. Các quyết định về cấu hình

Cách thử giống mục 3.3, một luồng, timeout 40 giây, tuần tự.

#### Có bật quy tắc 5 không

Quy tắc 5 viết tuyến tính trên lịch của người 1: bạn j ở tuần t+1 đòi tổng các bạn không lớn hơn j ở tuần t bằng ít nhất
1. Trên bộ 10 instance, tắt giải 4 ca (4-3-5, 5-3-7, 6-3-7, 4-4-5) còn bật giải 2 ca (5-5-6, 4-4-5). Bật mất cả ba ca
tắt giải được và chỉ giải thêm 5-5-6. Ta chốt tắt quy tắc 5, và bỏ ràng buộc đó khỏi mô hình.

#### Tham số Gurobi

Gurobi có rất nhiều tham số, nên ta thử bốn thay đổi so với mặc định, đều với quy tắc 5 tắt: `MIPFocus=1` (ưu tiên tìm
nghiệm khả thi), `Symmetry=2` (dò đối xứng mạnh hơn), `Heuristics=0.3` (dành nhiều thời gian hơn cho heuristic) và
`Cuts=0` (tắt cắt). Kết quả với hạt giống mặc định: mặc định giải 4 trên 10 ca, `MIPFocus=1` giải 5, `Symmetry=2` giải 4
(giống mặc định), `Heuristics=0.3` giải 3 và `Cuts=0` giải 4. `MIPFocus=1` chỉ hơn một ca, mà thời gian giải của MIP
thường rất nhạy với hạt giống, nên ta kiểm lại trên 5 instance (4-3-5, 5-3-7, 6-3-7, 5-5-6, 8-3-9) với ba hạt giống 0, 1
và 2. `MIPFocus=1` giải 4 trên 5 ca ở cả ba hạt giống, còn mặc định giải 3 trên 5 ca ở cả ba. Cái khác nhau là ca nào
giải được: mặc định giải 6-3-7 ở hạt giống 0 và 1 nhưng không ở hạt giống 2, và giải 5-5-6 chỉ ở hạt giống 2. Ta chốt
`MIPFocus=1`, kèm cảnh báo rằng lợi thế này nhỏ và kết quả từng ca phụ thuộc hạt giống.

#### Bắc cầu thêm sẵn

Mô hình luôn thêm toàn bộ ràng buộc bắc cầu ngay từ đầu, để chỉ có một đường chạy duy nhất. Ca lớn nhất của lưới
`capacity` là 8-5-10, với 3 × C(40,3) × 9 = 266 760 ràng buộc. Ngoài lưới, số này tăng theo lập phương số người
(9-9-10 khoảng 2,3 triệu), nên bộ nhớ và thời gian dựng mô hình sẽ là giới hạn trước tiên.

## 6. So sánh ba solver

### 6.1. Điều kiện đo

Mọi số đo ở tài liệu này lấy trên một máy: Intel Core i7-11370H (8 luồng), 15 GB RAM, nhân Linux 6.18, .NET 10.0.403.
Mỗi solver một luồng. Các công cụ: Kissat 4.0.4, drat-trim ở commit `2e3b2dc`, IBM CP Optimizer 22.2 (một worker),
Gurobi 13.0.3. Bộ 10 instance có độ dư từ 0 đến 5 và gồm ca vô nghiệm lẫn ca có lịch. Mỗi ô là một lần chạy với giới hạn
40 giây, vì các lần chạy lặp lại sát nhau (mục 2.4) và được xếp tuần tự trên máy không chạy việc nào khác. Số ô
hết giờ ghi là T.

### 6.2. Kết quả

Bảng dưới đặt ba solver với cấu hình đã chốt cạnh nhau (SAT: quy tắc 5 bật, bộ đếm tuần tự, kiểm DRAT; CP: chiến lược
tĩnh; ILP: `MIPFocus=1`). Chữ S là có lịch, U là vô nghiệm, số là giây.

| Instance | Độ dư | SAT | CP | ILP |
| --- | --- | --- | --- | --- |
| 4-3-5 | 1 | U 0,1 | U 0,2 | U 6,3 |
| 5-3-7 | 0 | S 0,1 | S 0,1 | T |
| 6-3-7 | 3 | S 0,6 | S 0,1 | S 7,8 |
| 6-3-8 | 1 | T | S 30,5 | T |
| 5-4-6 | 1 | U 36,4 | T | T |
| 7-3-9 | 2 | T | S 16,7 | T |
| 5-5-6 | 0 | S 0,2 | S 0,1 | S 27,7 |
| 8-3-9 | 5 | S 1,7 | S 0,1 | S 26,9 |
| 4-4-5 | 0 | S 0,1 | S 0,0 | S 0,2 |
| 6-4-6 | 5 | T | S 29,6 | T |
| Giải được | | 7 | 9 | 5 |

Cả mười instance đều được ít nhất một solver giải. CP giải nhiều nhất và là hướng duy nhất giải 6-3-8, 7-3-9 và 6-4-6.
SAT là hướng duy nhất chứng minh 5-4-6 vô nghiệm, và kết luận vô nghiệm của nó đã được drat-trim kiểm. ILP không giải
riêng ca nào, chậm hơn SAT và CP một đến hai bậc ở những ca cả ba cùng giải, và 4-3-5 là ca vô nghiệm duy nhất nó chứng
minh được. Giá trị còn lại của ILP là lịch gần hợp lệ khi hết giờ: ở 8-4-9 (số đo bằng bản đầu tiên của các solver, giới
hạn 300 giây) cả ba đều hết giờ, và lịch tốt nhất của ILP còn 135 lần gặp lặp.

Ba hướng bổ sung cho nhau: SAT cho kết luận vô nghiệm kiểm chứng được, CP cho lịch nhanh nhất, ILP cho lịch gần hợp lệ.
Không hướng nào tốt nhất ở mọi ca, đúng như nhận định đầu tài liệu.

## 7. Ngoài phạm vi

Dự án bỏ những hướng mà lịch hoặc kết luận do code ngoài solver tính ra, vì chúng đo cái gì đó khác với năng lực của
solver. Các hướng này vẫn có giá trị khi cần một lịch thật, và được ghi lại ở đây cùng nguồn.

Tiền kiểm bằng cận đếm và cận nhóm quyết định kết quả mà không gọi solver; mô hình của ba hướng tự suy ra hai cận này.
Dựng trực tiếp bằng trường hữu hạn cho ra lịch mà không cần tìm kiếm: với g là lũy thừa nguyên tố và p ≤ g, tuần a, nhóm
b gồm các ô nằm trên đường thẳng x = a·c + b của lưới p cột, g hàng trong GF(g), cho g tuần, và thêm một tuần "mỗi cột
là một nhóm" nếu p chia hết g. Các lịch 13-13-14, 11-11-12, 9-9-10, 8-8-9, 4-4-5, 8-4-9, 9-4-9, 9-3-10, 7-3-7, 5-3-5 và
16-4-17 dựng như vậy đã qua checker ba điều kiện. Bảng tra cứu kết quả đã biết (8-4-10 theo Aguado 2004 trong luận văn
của Triska, các hệ bộ ba Kirkman cho p = 3) thuộc cùng nhóm, và phần Kirkman cần đối chiếu nguồn trước khi dùng. Tabu
search (Dotú và Van Hentenryck) là thuật toán tìm lịch riêng, không dựa vào solver.

Một số hướng điều khiển solver từ bên ngoài. Chạy song song chế độ tìm lịch và chế độ chứng minh (có và không có quy tắc
5) rồi lấy kết quả đến trước bù được điểm yếu của quy tắc 5 ở mục 3.3, nhưng tốn gấp đôi CPU. Cube-and-conquer chia bài
theo lịch của người 1 rồi giải song song (Kirchweger và cộng sự). Tìm kiếm lân cận lớn cho CP giữ lịch gần đúng tốt
nhất, giải phóng một hai tuần rồi giải lại. Giải tăng dần cần giao diện IPASIR của solver SAT, mà Kissat dùng qua dòng
lệnh thì không có.

Column generation cho ILP cũng bị bỏ. Mỗi biến là cả một tuần hoàn chỉnh, và bài chính là max Σ λ_π với Σ a^π_ij λ_π ≤
b_ij. Giá trị LP của bài này trên toàn bộ tập cột bằng đúng cận đếm (n − 1)/(p − 1) − 1, nên ở nút gốc nó không bao giờ
chứng minh được vô nghiệm cho một instance đã nằm trong cận đếm. Phép liệt kê toàn bộ cột trên các instance nhỏ khớp
điều này.

| g-p | Số cột | LP | (n−1)/(p−1) − 1 | Tối ưu nguyên |
| --- | --- | --- | --- | --- |
| 3-2 | 8 | 4,0 | 4,0 | 4 |
| 4-2 | 60 | 6,0 | 6,0 | 6 |
| 3-3 | 36 | 3,0 | 3,0 | 3 |
| 5-2 | 544 | 8,0 | 8,0 | 8 |
| 4-3 | 1 296 | 4,5 | 4,5 | 3 |
| 4-4 | 13 824 | 4,0 | 4,0 | chưa chạy |

Khoảng cách giữa LP và nghiệm nguyên là có thật: ở 4-3, LP cho 4,5 trong khi tối ưu nguyên chỉ là 3. Mọi chứng minh phải
đến từ cây rẽ nhánh, nên column generation không có lợi thế so với mô hình cặp ở điều ta quan tâm. Công cụ phá đối xứng
satsuma (Anders và cộng sự) cùng loại với BreakID nhưng chưa được thử, vì bản dựng sẵn cho Linux chỉ có phiên bản cũ.

## 8. Giới hạn

Mọi kết quả đến từ một máy, mỗi ô một lần chạy, giới hạn 40 giây. Thời gian lặp lại sát nhau (mục 2.4), nhưng một
ca sát giới hạn vẫn có thể đổi kết luận giữa hai lần chạy, và việc lặp lại mới được kiểm trên một ca CP. Các cấu hình được chọn trên đúng 10 instance, nên
chúng có thể không tối ưu cho các kích thước khác; đặc biệt, hai quyết định về quy tắc 5 (bật cho SAT, tắt cho CP và
ILP) dựa trên vài ca khác nhau.

Với ILP, kết quả từng ca nhạy với hạt giống: ca nào giải được thay đổi giữa các hạt giống dù tổng số ca ổn định (mục
5.4). Với SAT, việc BreakID báo 0 phép đối xứng chưa được giải thích.
Proof DRAT chứng minh công thức đã thêm quy tắc phá đối xứng là vô nghiệm, không chứng minh các quy tắc đó đúng.

Chương trình chưa ghi số liệu bên trong từng solver (số biến, số mệnh đề, số lần thất bại, số nút), và chỉ chạy trên
Linux (xem [running.md](running.md)). Hiệu năng ở các lưới lớn hơn bộ 10 instance, và các ca khó như 6-6-7 hay 10-6-7,
chưa được đo.

## Nguồn tham khảo

- Kieu, Nguyen,
  To. [An efficient SAT encoding for solving the Social Golfer Problem](https://www.rairo-ro.org/articles/ro/pdf/2026/01/ro250245.pdf).
  RAIRO-Oper. Res. 60 (2026) 173–199.
- Triska, Musliu. [An improved SAT formulation for the social golfer problem](https://www.metalevel.at/sgpsat.pdf). Ann.
  Oper. Res. 194 (2012).
- Gent,
  Lynce. [A SAT encoding for the social golfer problem](https://homepages.dcc.ufmg.br/~nvieira/cursos/asi/SAT/sat2.pdf).
- Lardeux, Monfroy, Crawford,
  Soto. [Set constraint model and automated encoding into SAT](https://link.springer.com/article/10.1007/s10479-015-1914-5).
  Ann. Oper. Res. 235 (2015).
- Liu, Löffler,
  Hofstedt. [Solving the Social Golfers Problems by Constraint Programming in Sequential and Parallel](https://www.scitepress.org/Papers/2019/72523/72523.pdf).
  ICAART 2019.
- Devriendt, Bogaerts, Bruynooghe,
  Denecker. [Improved Static Symmetry Breaking for SAT](https://link.springer.com/10.1007/978-3-319-40970-2_8)
  (BreakID). SAT 2016.
- Triska. [Solution Methods for the Social Golfer Problem](https://www.metalevel.at/mst.pdf) (luận văn).
- Triska, Musliu. [An effective greedy heuristic for the Social Golfer Problem](https://www.metalevel.at/sgpgreedy.pdf).
- Dotú, Van Hentenryck. [Scheduling Social Golfers Locally](https://www.sciweavers.org/node/120727). CPAIOR 2005.
- Anders, Brenner, Rattan. [Satsuma: Structure-based Symmetry Breaking in SAT](https://jair.org/index.php/jair/article/view/18744). JAIR 85 (2026).
- Kirchweger, Xia, Peitl, Szeider. [Smart Cubing for Graph Search](https://arxiv.org/pdf/2501.17201) (SAT Modulo Symmetries, cube-and-conquer).
