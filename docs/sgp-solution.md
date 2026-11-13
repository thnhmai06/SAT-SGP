# Giải Social Golfer Problem bằng SAT, CP và ILP

Nov 12, 2026 · @Chính

## Tóm tắt

Không có solver nào tốt nhất cho mọi instance SGP. Thiết kế vì vậy dùng cả ba hướng SAT, CP, ILP trên một nền chung, và giao cho mỗi hướng việc nó làm tốt nhất.

| Hướng | Vai trò chính | Điểm cốt lõi |
| --- | --- | --- |
| SAT | Chứng minh vô nghiệm, kèm proof kiểm chứng được | Biến cuộc gặp hai chiều; ràng buộc "gặp đúng một lần" cho instance sát cận |
| CP | Đối chứng cho SAT; thử chiến lược tìm kiếm | AllDifferent theo nhóm tuần 1; heuristic có học; tìm kiếm lân cận lớn |
| ILP | Lịch gần hợp lệ khi không có lịch hoàn hảo | Mô hình cặp không nhãn nhóm; bản phạt tối thiểu số lần gặp lặp |

Nền chung gồm bốn quyết định:

1. **Năm quy tắc phá đối xứng** dùng chung cho cả ba hướng. Trên ca vô nghiệm 4-3-5, chúng giảm số nút tìm kiếm khoảng 50 lần.
2. **Hai chế độ chạy:** chế độ tìm lịch và chế độ chứng minh, vì phá đối xứng mạnh có thể làm chậm việc tìm lịch.
3. **Dựng trực tiếp bằng trường hữu hạn** cho mọi g-p với g là lũy thừa nguyên tố. Cách này giải ngay 8-4-9, 9-4-9, 13-13-14, ba instance mà SAT của paper NSE hết giờ.
4. **Tìm kiếm cục bộ** làm nguồn lịch khởi đầu và cận dưới cho cả ba hướng.

Khuyến nghị theo mục đích sử dụng:

| Mục đích | Dùng |
| --- | --- |
| Tìm lịch nhanh | Dựng trực tiếp nếu áp dụng được; nếu không, tìm kiếm cục bộ rồi SAT hoặc CP ở chế độ tìm lịch |
| Chứng minh vô nghiệm | SAT ở chế độ chứng minh, kèm proof DRAT; CP ở chế độ chứng minh làm đối chứng |
| Tìm số tuần lớn nhất | Vòng lặp thu hẹp khoảng cận dưới, cận trên, phối hợp hai dòng trên |
| Lịch gần hợp lệ khi không có lịch hoàn hảo | ILP bản phạt |

## 1. Bài toán

Có n = g × p người chơi golf. Mỗi tuần họ chia thành g nhóm, mỗi nhóm p người. Hai người đã chung nhóm một lần thì không được chung nhóm lần nữa. Instance được viết là g-p-w, với w là số tuần.

Một lịch hợp lệ thỏa ba điều kiện:

1. Mỗi người thuộc đúng một nhóm trong mỗi tuần.
2. Mỗi nhóm có đúng p người.
3. Mỗi cặp người chung nhóm tối đa một lần trong toàn bộ lịch.

Bài có hai phiên bản. **Khả thi:** với g-p-w cố định, tìm một lịch hoặc chứng minh không tồn tại. **Tối ưu:** với g-p cố định, tìm w lớn nhất.

### Ví dụ nhỏ nhất: 2-2-3

Bốn người, hai nhóm đôi, ba tuần:

| Tuần | Nhóm 1 | Nhóm 2 | Cặp mới gặp |
| --- | --- | --- | --- |
| 1 | 1, 2 | 3, 4 | 12, 34 |
| 2 | 1, 3 | 2, 4 | 13, 24 |
| 3 | 1, 4 | 2, 3 | 14, 23 |

Sau ba tuần, cả 6 cặp đều đã gặp đúng một lần. Tuần thứ tư là không thể: người 1 đã gặp hết 2, 3, 4.

### Cận đếm: vì sao có giới hạn số tuần

Mỗi tuần, mỗi người gặp p − 1 người mới, và chỉ có n − 1 người khác để gặp. Vậy w(p − 1) ≤ n − 1.

Ví dụ bài gốc 8-4 (32 người, nhóm 4): mỗi tuần mỗi người gặp 3 người mới, có 31 người để gặp, nên tối đa 10 tuần.

Phần còn thừa gọi là **độ dư** d = (n − 1) − w(p − 1): số người mà mỗi người sẽ không bao giờ gặp. Với 8-4-10 thì d = 31 − 30 = 1. Với 2-2-3 thì d = 0: mọi cặp phải gặp đúng một lần. Instance có d = 0 là instance chặt nhất và được xử lý riêng (mục 3, mục 4).

### Ký hiệu

| Ký hiệu | Ý nghĩa |
| --- | --- |
| i, j ∈ {1..n} | người; khi nói về cặp thì quy ước i < j |
| k ∈ {1..g} | nhóm |
| t ∈ {1..w} | tuần |
| B\_k | nhóm k của tuần 1 sau khi cố định: {(k−1)p+1, …, kp} |
| b\_ij | 0 nếu i, j đã chung nhóm ở tuần 1, ngược lại 1 |
| d | độ dư, (n − 1) − w(p − 1) |
| A | người đầu của các nhóm B\_1..B\_p: {1, p+1, 2p+1, …, (p−1)p+1} |

## 2. Nền chung cho cả ba hướng

Cả ba hướng dùng chung một bộ tiền kiểm, một bộ phá đối xứng và một checker. Điều này vừa giúp so sánh công bằng, vừa tránh làm lại cùng một việc ba lần.

### 2.1. Tiền kiểm: loại instance trước khi gọi solver

| Kiểm tra | Vô nghiệm khi | Ví dụ |
| --- | --- | --- |
| Cận đếm | p > 1 và w(p − 1) > n − 1 | 8-4-11: cần 33 cuộc gặp, chỉ có 31 người |
| Cận nhóm | w ≥ 2 và p > g | 2-3-2: nhóm {1,2,3} tuần 1 phải tách ra 3 nhóm khác nhau ở tuần 2, nhưng chỉ có 2 nhóm |
| Tầm thường | p = 1 hoặc w = 1 | luôn có nghiệm |
| Tra cứu | instance nằm trong bảng kết quả đã biết ở mục 2.4 | 13-13-14 có nghiệm; 6-6-7 vô nghiệm |

Kết quả do tiền kiểm quyết định được ghi riêng, không tính là solver giải được.

### 2.2. Phá đối xứng: năm quy tắc

Một lịch có rất nhiều "bản sao": đổi tên người, đổi nhãn nhóm, đổi thứ tự tuần đều cho một lịch khác về hình thức nhưng giống về bản chất. Khi chứng minh vô nghiệm, solver phải loại từng bản sao một. Phá đối xứng là thêm ràng buộc chỉ giữ lại một đại diện.

Ví dụ xuyên suốt: instance 3-3-4, 9 người, nhóm 3, bốn tuần.

**Quy tắc 1: cố định tuần 1.** Đổi tên người sao cho tuần 1 luôn là {1,2,3} {4,5,6} {7,8,9}. Hệ quả: các cặp cùng nhóm ở tuần 1 (như 1-2, 4-6) bị cấm gặp lại ở mọi tuần sau.

**Quy tắc 2: cố định nhãn nhóm.** Người 1, 2, 3 đã chung nhóm nên từ tuần 2 trở đi họ luôn ở ba nhóm khác nhau. Đặt người i vào nhóm i (với i ≤ min(g, p)). Nhãn "nhóm 1, 2, 3" không còn hoán đổi được.

**Quy tắc 3: cố định nhóm 1 của tuần 2.** Ở tuần 2, người 1 phải đi với một người từ {4,5,6} và một người từ {7,8,9}. Trong mỗi nhóm tuần 1, ba người đổi tên cho nhau được mà tuần 1 không đổi. Vậy luôn đổi tên được để hai người đó là 4 và 7:

|  | Không có quy tắc | Có quy tắc |
| --- | --- | --- |
| Nhóm 1 tuần 2 | {1, 5, 9} hoặc {1, 6, 8} hoặc 7 khả năng khác | luôn là {1, 4, 7} |

Tổng quát: nhóm 1 tuần 2 bằng A = {1, p+1, 2p+1, …, (p−1)p+1}.

**Quy tắc 4: sắp các nhóm tự do.** Quy tắc 2 chỉ cố định nhãn của p nhóm đầu. Khi g > p, các nhóm còn lại vẫn đổi nhãn được. Ví dụ 6-3 (18 người): nhóm 1, 2, 3 đã cố định; nhóm 4, 5, 6 thì chưa.

|  | Nhóm 4 | Nhóm 5 | Nhóm 6 |
| --- | --- | --- | --- |
| Cách viết A | 5, 10, 15 | 6, 11, 13 | 4, 12, 17 |
| Cách viết B (cùng một tuần) | 4, 12, 17 | 5, 10, 15 | 6, 11, 13 |

Quy tắc chỉ giữ cách viết B: các nhóm p+1..g sắp theo người nhỏ nhất (4 < 5 < 6). Mỗi tuần có (g − p)! cách viết, nên quy tắc loại ((g − p)!)^(w−1) bản sao. Phần lớn instance khó đều có g > p (8-4, 6-3, 7-3, 9-3, 10-3), nên quy tắc này có tác dụng đúng chỗ cần.

**Quy tắc 5: sắp các tuần.** Sau các quy tắc trên, tuần 3..w vẫn đổi chỗ cho nhau được. Gọi a\_t là bạn cùng nhóm có số nhỏ nhất của người 1 ở tuần t. Người 1 không gặp ai hai lần nên các a\_t đôi một khác nhau; ép a\_2 < a\_3 < … < a\_w.

Với 3-3-4: nếu tuần 3 người 1 đi với {1,6,8} và tuần 4 đi với {1,5,9}, thì a\_3 = 6, a\_4 = 5, sai thứ tự. Đổi chỗ hai tuần là xong. Quy tắc 3 đặt a\_2 = p+1, giá trị nhỏ nhất có thể, nên hai quy tắc dùng chung được.

Kết quả đếm trên 3-3-4: chỉ với quy tắc 1 và 2 còn 72 lịch; với cả năm quy tắc còn 4 lịch. Không quy tắc nào làm mất nghiệm (chi tiết ở mục 7).

### 2.3. Hai chế độ chạy: tìm lịch và chứng minh

Phá đối xứng giúp chứng minh vô nghiệm, nhưng có thể cản việc tìm lịch: nó xóa bớt những lịch mà chiến lược tìm kiếm lẽ ra gặp đầu tiên.

Ví dụ 6-2-11 với tìm kiếm DFS đơn giản: không sắp tuần thì tìm ra lịch sau 506 nút; có sắp tuần thì quá 30 triệu nút vẫn chưa ra. Ngược lại, trên ca vô nghiệm 4-3-5, sắp tuần giảm số nút từ 7,4 triệu xuống 1,5 triệu.

| Chế độ | Phá đối xứng | Dùng khi |
| --- | --- | --- |
| Tìm lịch | Quy tắc 1 đến 4 | kỳ vọng có lịch |
| Chứng minh | Cả năm quy tắc | kỳ vọng vô nghiệm, hoặc w sát cận trên |

Khi chưa biết trước, chạy song song cả hai và ghi chế độ nào kết thúc trước.

### 2.4. Dựng trực tiếp: có lịch mà không cần solver

Với g là lũy thừa số nguyên tố và p ≤ g, có thể dựng lịch g-p-g bằng phép tính trong trường hữu hạn GF(g), và g-p-(g+1) nếu p chia hết g.

Cách dựng: mỗi người là một ô (c, x) trên lưới p cột × g hàng. Tuần a, nhóm b gồm các ô nằm trên "đường thẳng" x = a·c + b. Hai đường thẳng khác hệ số góc cắt nhau đúng một điểm, nên hai người khác cột gặp nhau đúng một tuần.

Ví dụ 3-3 trong GF(3). Đánh số người theo cột: cột 0 là 1, 2, 3; cột 1 là 4, 5, 6; cột 2 là 7, 8, 9.

| Tuần | Quy tắc | Nhóm 1 | Nhóm 2 | Nhóm 3 |
| --- | --- | --- | --- | --- |
| a = 0 | x = b (đường ngang) | 1, 4, 7 | 2, 5, 8 | 3, 6, 9 |
| a = 1 | x = c + b | 1, 5, 9 | 2, 6, 7 | 3, 4, 8 |
| a = 2 | x = 2c + b | 1, 6, 8 | 2, 4, 9 | 3, 5, 7 |
| thêm | mỗi cột là một nhóm | 1, 2, 3 | 4, 5, 6 | 7, 8, 9 |

Bốn tuần, mọi cặp gặp đúng một lần: đây là lời giải 3-3-4. Tuần "thêm" chỉ có khi p chia hết g.

Áp vào 10 instance mà SAT của paper NSE hết giờ sau 900 giây:

| Instance | Trạng thái ngoài solver | Nguồn |
| --- | --- | --- |
| 13-13-14 | Có lịch | Dựng trong GF(13), đã qua checker |
| 8-4-9 | Có lịch | Dựng trong GF(8), đã qua checker |
| 9-4-9 | Có lịch | Dựng trong GF(9), đã qua checker |
| 8-4-10 | Có lịch | Lời giải của Aguado (2004), theo luận văn của Triska |
| 7-3-10, 9-3-12, 10-3-13 | Có lịch | Hệ bộ ba Kirkman và gần-Kirkman; cần đối chiếu nguồn |
| 6-4-7, 9-4-10, 10-6-7 | Chưa xác định | Mục tiêu thật sự cho solver |

Lịch dựng trực tiếp được báo cáo riêng, không tính vào thành tích solver. Nó được dùng làm cận dưới cho bài tối ưu và làm điểm khởi đầu cho solver, sau khi đổi tên về dạng chuẩn của năm quy tắc.

### 2.5. Tìm kiếm cục bộ

Với bài tìm lịch, tabu search đơn giản rất mạnh: Dotú và Van Hentenryck giải phần lớn instance trong vài giây mà không cần phá đối xứng. Nó không chứng minh được vô nghiệm, nên không thay ba hướng mà phục vụ chúng.

- **Trạng thái:** một lịch đúng điều kiện 1 và 2, có thể còn gặp lặp.
- **Hàm phạt:** tổng số lần gặp lặp. Ví dụ cặp 1-5 gặp 3 lần thì phạt 2.
- **Nước đi:** đổi chỗ hai người khác nhóm trong cùng một tuần, ưu tiên người đang dính xung đột.
- **Tabu:** cấm đổi lại cặp vừa đổi trong một số vòng; khởi động lại khi đình trệ.

Vai trò: nguồn cận dưới và lịch khởi đầu, bài toán con heuristic của hướng ILP, và mốc so sánh trung thực cho chế độ tìm lịch.

### 2.6. Quy trình xử lý một instance

Mỗi instance đi qua các bước: tiền kiểm, dựng mô hình, gọi solver, giải mã, checker độc lập, lưu kết quả. Checker kiểm lại ba điều kiện trên lịch đầu ra, không dùng lại mã mô hình. Kết quả có ba trạng thái: SAT (có lịch, qua checker), UNSAT (solver kết luận vô nghiệm, cần proof nếu muốn kiểm chứng), TIMEOUT (chưa kết luận, không phải vô nghiệm).

Với bài tối ưu, quy trình thu hẹp khoảng \[L, U\]: U là cận đếm, L là số tuần của lịch tốt nhất đã có. Lịch w tuần bỏ bớt một tuần vẫn hợp lệ, nên SAT ở w nâng L lên w, còn UNSAT ở w hạ U xuống w − 1.

Ví dụ 8-4: cận đếm cho U = 10, dựng GF(8) cho L = 9. Chỉ cần giải một bài khả thi duy nhất là 8-4-10.

&#91;embedded content: quy trình xử lý một instance · 6 bước, 1 vòng lặp cho bài tối ưu\]

Tiền kiểm chặn trước các instance đã biết đáp án; lịch dựng trực tiếp vừa vào báo cáo riêng, vừa làm điểm khởi đầu cho solver.

## 3. Hướng SAT

SAT là hướng chính để chứng minh vô nghiệm: solver CDCL (Kissat, CaDiCaL) vừa mạnh, vừa xuất được proof DRAT để kiểm chứng độc lập. Mục tiêu của mô hình là CNF gọn và lan truyền mạnh.

### 3.1. Biến

- G\[i,k,t\]: người i ở nhóm k trong tuần t.
- M\[i,j,t\]: người i và j chung nhóm trong tuần t.

Chỉ sinh biến từ tuần 2 trở đi, vì tuần 1 đã cố định. Không sinh M cho các cặp đã gặp ở tuần 1.

### 3.2. Ràng buộc

| Ràng buộc | Cách mã hóa |
| --- | --- |
| Mỗi người đúng một nhóm mỗi tuần | Một mệnh đề "ít nhất một" và một ràng buộc "nhiều nhất một" (từng cặp khi g nhỏ, bộ đếm tuần tự khi g lớn) |
| Mỗi nhóm tối đa p người | Bộ đếm "tối đa p" trên cột G\[·,k,t\] |
| Chung nhóm khi và chỉ khi M đúng | ¬G\[i,k,t\] ∨ ¬G\[j,k,t\] ∨ M\[i,j,t\], cùng hai mệnh đề chiều ngược ¬M\[i,j,t\] ∨ ¬G\[i,k,t\] ∨ G\[j,k,t\] và đối xứng |
| Mỗi cặp gặp tối đa một lần | "Nhiều nhất một" trên M\[i,j,2..w\] (từng cặp khi w ≤ 6, bộ đếm khi lớn hơn) |
| Cặp đã gặp ở tuần 1 không gặp lại | ¬G\[i,k,t\] ∨ ¬G\[j,k,t\] cho mọi nhóm k |
| Mỗi tuần gặp đúng p − 1 người | Tổng M\[i,·,t\] = p − 1 (dư thừa, giúp suy luận) |
| Gặp đúng một lần khi độ dư bằng 0 | M\[i,j,2\] ∨ … ∨ M\[i,j,w\] cho mọi cặp chưa gặp ở tuần 1 |

**Vì sao chỉ cần "tối đa p".** Có g·p người, g nhóm, mỗi nhóm tối đa p, thì nhóm nào cũng đủ đúng p. Ví dụ 3-3: 9 người vào 3 nhóm, nhóm nào thiếu thì nhóm khác phải vượt 3.

**Vì sao có biến M.** Không có M, để cấm cặp 1-5 gặp hai lần phải viết một mệnh đề cho mỗi cặp tuần và mỗi cặp nhóm. Có M, chỉ cần nói "M\[1,5,·\] đúng tối đa một lần". Với 9-9-10, phần này giảm từ khoảng 11,8 triệu mệnh đề xuống khoảng 0,44 triệu.

**Vì sao M phải hai chiều.** Nếu chỉ có chiều "chung nhóm thì M đúng", solver có thể bật M tùy ý, và các ràng buộc đếm trên M (hai dòng cuối của bảng) trở nên sai.

**Vì sao cần "gặp đúng một lần" khi độ dư bằng 0.** Ở instance 3-3-4, mỗi người có 8 người khác và gặp 2 × 4 = 8 lượt. Không thừa chỗ nào, nên mọi cặp phải gặp đúng một lần. Khi solver đã gán xong tuần 2, 3 mà cặp 1-9 chưa gặp, mệnh đề này ép ngay 1 và 9 chung nhóm ở tuần 4, thay vì chờ bộ đếm nhóm tràn. Instance có độ dư bằng 0 gồm p-p-(p+1), 5-3-7, 7-3-10, 9-3-13, và ca vô nghiệm nổi tiếng 6-6-7.

### 3.3. Phá đối xứng bằng mệnh đề

| Quy tắc (mục 2.2) | Mệnh đề |
| --- | --- |
| Cố định tuần 1 | Không cần biến; thay bằng ràng buộc "cặp đã gặp ở tuần 1" |
| Cố định nhãn nhóm | Mệnh đề đơn G\[i,i,t\] với i ≤ min(g, p) |
| Cố định nhóm 1 tuần 2 | Mệnh đề đơn: G\[j,1,2\] đúng với j ∈ A, sai với j khác |
| Sắp nhóm tự do | ¬G\[j,k,t\] với k > p và j < k; và ¬G\[j,k+1,t\] ∨ G\[1,k,t\] ∨ … ∨ G\[j−1,k,t\] |
| Sắp tuần | Mọi bạn j > p của người 1 ở tuần t+1 đòi một bạn nhỏ hơn (và > p) ở tuần t: ¬G\[j,1,t+1\] ∨ G\[p+1,1,t\] ∨ … ∨ G\[j−1,1,t\] |

Ví dụ cho dòng "sắp nhóm tự do" với 6-3: người 4 không thể ở nhóm 5 hay 6, vì nếu vậy nhóm 4 không còn ai nhỏ hơn 4 để đứng đầu.

Dòng "sắp tuần" chỉ bật ở chế độ chứng minh.

### 3.4. Kỹ thuật ở mức solver

| Kỹ thuật | Ý tưởng | Dùng khi |
| --- | --- | --- |
| Khởi tạo phase | Đặt giá trị đầu của G theo một lịch gần đúng từ tìm kiếm cục bộ | Chế độ tìm lịch |
| Giải tăng dần | Một solver, thêm từng tuần, giữ mệnh đề đã học | Bài tối ưu; không dùng chung với "gặp đúng một lần" vì ràng buộc đó phụ thuộc w |
| Phá đối xứng tự động | Chạy BreakID hoặc satsuma trên CNF chỉ có quy tắc 1 | Cấu hình đối chứng: năm quy tắc viết tay đã đủ chưa? |
| Cube-and-conquer | Tách bài theo lịch của người 1 rồi tuần 2, giải song song | Ca vô nghiệm khó, khi được dùng nhiều luồng |
| Phá đối xứng động | Propagator ngoài loại lịch không chuẩn tắc trong lúc tìm | Hướng nghiên cứu xa, chỉ khi cách tĩnh không đủ |

### 3.5. Thứ tự làm

1. Cận nhóm, bỏ biến tuần 1, quy tắc cố định nhóm 1 tuần 2 và sắp nhóm tự do. Gần như chỉ là mệnh đề đơn, rủi ro thấp.
2. M hai chiều, rồi "gặp đúng một lần" cho instance độ dư bằng 0, rồi ràng buộc đếm dư thừa.
3. Sắp tuần và hai chế độ chạy.
4. So sánh cách mã hóa bộ đếm: tuần tự, totalizer, cardinality network, NSC của paper NSE.
5. Proof DRAT cho mọi kết quả UNSAT, rồi chạy benchmark chính thức.
6. Tùy chọn: các kỹ thuật ở mục 3.4.

## 4. Hướng CP

CP mạnh ở chỗ kiểm soát được chiến lược tìm kiếm và có ràng buộc toàn cục lan truyền mạnh. CP là đối trọng của SAT ở cả hai chế độ, và là nơi thử các chiến lược tìm kiếm.

### 4.1. Biến

X\[i,t\] ∈ {1..g} là nhóm của người i ở tuần t. Mỗi biến nhận đúng một giá trị, nên "mỗi người đúng một nhóm" tự động đúng. Tuần 1 được gán sẵn.

### 4.2. Ràng buộc

| Ràng buộc | Cách viết |
| --- | --- |
| Mỗi nhóm đúng p người | Một global cardinality cho cả tuần |
| Mỗi cặp gặp tối đa một lần | Số tuần có X\[i,t\] = X\[j,t\] tối đa 1 |
| Người cùng nhóm tuần 1 tách ra | AllDifferent trên X\[·,t\] của mỗi nhóm tuần 1, mỗi tuần t ≥ 2 |
| Gặp đúng một lần khi độ dư bằng 0 | Đổi ràng buộc "tối đa 1" thành "đúng 1" cho các cặp chưa gặp ở tuần 1 |
| Biến cuộc gặp (tùy chọn) | M\[i,j,t\] ↔ (X\[i,t\] = X\[j,t\]), kèm tổng M\[i,·,t\] = p − 1 |

**Vì sao dùng AllDifferent.** Ba người của một nhóm tuần 1 phải vào ba nhóm khác nhau ở mọi tuần sau. Viết bằng một AllDifferent thì lan truyền mạnh hơn hẳn so với các cặp ≠ rời rạc.

Ví dụ 3-3, tuần 3, nhóm tuần 1 là {4,5,6}: giả sử 5 và 6 đều chỉ còn được vào nhóm 2 hoặc 3, còn 4 vẫn có thể vào nhóm 1, 2 hoặc 3. Các cặp ≠ rời rạc không suy ra được gì. AllDifferent thấy 5 và 6 đã chiếm trọn nhóm 2 và 3, nên gán ngay 4 vào nhóm 1.

Minh họa lan truyền trên 2-2-3:

| Bước | Nhóm 1 | Nhóm 2 | Suy luận |
| --- | --- | --- | --- |
| Tuần 1 | 1, 2 | 3, 4 | Gán sẵn. Cặp 12 và 34 không được gặp lại |
| Tuần 2 | 1, 3 | 2, 4 | Cố định nhãn nhóm đặt 1 vào nhóm 1, 2 vào nhóm 2; cố định nhóm 1 tuần 2 cho A = {1, 3}; 4 còn lại sang nhóm 2 |
| Tuần 3 | 1, 4 | 2, 3 | 13 và 24 đã gặp, nên 3 phải sang nhóm 2, 4 phải sang nhóm 1 |

Cả lịch được xác định bằng lan truyền, không cần rẽ nhánh lần nào.

### 4.3. Phá đối xứng

| Quy tắc (mục 2.2) | Cách viết |
| --- | --- |
| Cố định tuần 1 | Gán sẵn X\[·,1\] |
| Cố định nhãn nhóm | X\[i,t\] = i với t ≥ 2, i ≤ min(g, p) |
| Cố định nhóm 1 tuần 2 | X\[j,2\] = 1 với j ∈ A; X\[j,2\] ≠ 1 với j khác |
| Sắp nhóm tự do | Các giá trị p+1..g xuất hiện lần đầu theo thứ tự tăng khi đọc người 1, 2, 3, … (value precedence); phần rẻ nhất là thu miền X\[j,t\] ≤ max(p, j) |
| Sắp tuần | a\_t = người nhỏ nhất (lớn hơn p) có X\[·,t\] = 1; ép a\_2 < a\_3 < … < a\_w. Chỉ ở chế độ chứng minh |

### 4.4. Chiến lược tìm kiếm

Bốn chiến lược được so sánh, mỗi cái đo riêng:

- **Tĩnh:** gán theo tuần rồi theo người, chọn biến miền nhỏ nhất, giá trị nhỏ nhất; có và không có restart.
- **Có học:** dom/wdeg hoặc heuristic mặc định của solver, ưu tiên biến hay gây xung đột.
- **Theo độ tự do:** xếp người vào nhóm sao cho các cặp mới tạo ra còn nhiều khả năng gặp nhất ở các tuần sau (ý tưởng của Triska và Musliu).
- **Tìm kiếm lân cận lớn** cho chế độ tìm lịch: giữ lịch gần đúng tốt nhất, giải phóng một hai tuần rồi giải lại.

### 4.5. Các cách biểu diễn để so sánh

| Biểu diễn | Biến | Cách cấm gặp lặp | Ghi chú |
| --- | --- | --- | --- |
| Gán nhóm (chính) | X\[i,t\] ∈ {1..g} | Đếm số tuần chung nhóm | Không có đối xứng thứ tự trong nhóm |
| Tập hợp | S\[t,k\] là tập p người | Giao của hai nhóm khác tuần có tối đa 1 người | Mô hình kinh điển của cộng đồng CP; cần solver có biến tập hợp |
| Chỉ số cặp | Y\[t,k,q\] là người thứ q của nhóm, tăng dần | Một AllDifferent trên mã cặp n·Y\[q\] + Y\[q′\] của toàn lịch | Một ràng buộc toàn cục thay cho hàng nghìn ràng buộc tổng |
| Boolean thuần | G, M như hướng SAT | Như hướng SAT | Cho solver lazy clause generation (như CP-SAT); gần hướng SAT, cần ghi rõ khi so sánh |

Ví dụ biểu diễn chỉ số cặp, n = 9: nhóm (1, 5, 9) sinh ba mã cặp 9·1+5 = 14, 9·1+9 = 18, 9·5+9 = 54. Nếu tuần khác có nhóm chứa cả 1 và 5, mã 14 xuất hiện hai lần và AllDifferent bác bỏ.

### 4.6. Thứ tự làm

1. Biến gán nhóm, global cardinality, AllDifferent theo nhóm tuần 1, cận nhóm.
2. Bốn quy tắc phá đối xứng đầu; kiểm trên ca nhỏ rằng không mất nghiệm.
3. Quy tắc sắp tuần và hai chế độ chạy.
4. Bốn chiến lược tìm kiếm.
5. "Gặp đúng một lần" cho instance độ dư bằng 0, rồi biến cuộc gặp.
6. Ít nhất một biểu diễn khác; chỉ số cặp là dễ nhất nếu solver không có biến tập hợp.

## 5. Hướng ILP

ILP dùng mô hình cặp không nhãn nhóm kèm bản phạt. Giá trị riêng của hướng này là lịch gần hợp lệ với số lần gặp lặp tối thiểu. Column generation là mở rộng tùy chọn, có tiêu chí dừng rõ ràng, vì cận LP của nó ở nút gốc không tốt hơn cận đếm (mục 5.3).

### 5.1. Mô hình cặp không nhãn nhóm

Chỉ dùng biến y\[i,j,t\] = 1 nếu i và j chung nhóm ở tuần t, cho cặp chưa gặp ở tuần 1 và t ≥ 2. Không có biến nào nói "người i ở nhóm số mấy".

| Ràng buộc | Công thức | Ý nghĩa |
| --- | --- | --- |
| Bậc | tổng theo j của y\[i,j,t\] = p − 1 | mỗi tuần mỗi người có đúng p − 1 bạn cùng nhóm |
| Bắc cầu | y\[i,j,t\] + y\[j,k,t\] − y\[i,k,t\] ≤ 1 | nếu i cùng nhóm j và j cùng nhóm k thì i cùng nhóm k |
| Gặp tối đa một lần | tổng theo t của y\[i,j,t\] ≤ 1 (bằng 1 khi độ dư bằng 0) | điều kiện 3 của bài toán |

Ví dụ bắc cầu: nếu tuần 2 có y\[1,5\] = 1 và y\[5,9\] = 1 thì ràng buộc ép y\[1,9\] = 1. Ba quan hệ "chung nhóm" khép kín thành nhóm {1,5,9}, và bậc p − 1 = 2 đảm bảo nhóm có đúng 3 người.

**Vì sao bỏ nhãn nhóm.** Mô hình có nhãn nhóm chứa (g!)^w cách đặt nhãn cho cùng một lịch, và LP không phá được đối xứng này. Nhóm {1,5,9} ở đây không có số thứ tự, nên đối xứng nhãn biến mất ngay từ mô hình. Hai quy tắc phá đối xứng liên quan đến nhãn (cố định nhãn nhóm, sắp nhóm tự do) vì vậy không cần.

Phá đối xứng còn lại: cố định nhóm 1 tuần 2 là gán sẵn y\[i,j,2\] = 1 cho mọi cặp trong A; sắp tuần viết tuyến tính trên lịch của người 1, y\[1,j,t+1\] ≤ tổng của y\[1,j′,t\] với p < j′ < j.

**Kích thước.** Số ràng buộc bắc cầu khoảng 3 × C(n,3) × (w − 1). Với 8-4-10 là khoảng 134 nghìn, chấp nhận được. Với 9-9-10 là khoảng 2,3 triệu, nên thêm dần khi bị vi phạm (lazy constraints).

### 5.2. Bản phạt

Cho phép gặp lặp bằng biến phạt s\[i,j\] ≥ 0 ở vế phải ràng buộc gặp, và tối thiểu tổng phạt.

- Mục tiêu bằng 0: có lịch hợp lệ.
- Hết giờ mà mục tiêu còn dương: chưa kết luận, nhưng lịch tốt nhất vẫn dùng được. Một lịch chỉ có vài cặp gặp hai lần thường vẫn chấp nhận được cho một câu lạc bộ thật.

Đây là lý do chính để giữ hướng ILP: SAT và CP chỉ trả lời có hoặc không, còn ILP cho được lịch "tốt nhất có thể" bất cứ lúc nào.

### 5.3. Giới hạn của LP

LP của mô hình cặp yếu: đặt mọi y = (p − 1)/(n − p) thì mọi ràng buộc đều thỏa, miễn w không vượt cận đếm. Một cách tự nhiên để có LP mạnh hơn là column generation: mỗi biến là cả một tuần hoàn chỉnh (một "cột"), và bài chính là:

```latex
\max \sum_\pi \lambda_\pi \quad \text{s.t.} \quad \sum_\pi a^\pi_{ij}\,\lambda_\pi \le b_{ij} \;\; \forall i<j, \qquad \lambda_\pi \in \{0,1\}
```

Trong đó a^π\_ij = 1 nếu tuần π xếp i, j chung nhóm. Số tuần lớn nhất bằng 1 cộng giá trị tối ưu. Với 3-3, cột {1,5,9}{2,6,7}{3,4,8} là một biến λ.

**Mệnh đề.** Với p ≤ g, giá trị LP của bài này trên toàn bộ tập cột đúng bằng (n − 1)/(p − 1) − 1. Nghĩa là cận trên số tuần từ LP bằng đúng cận đếm.

Ý tưởng chứng minh, qua ví dụ 3-3:

- **Không thể cao hơn.** Có 36 cặp, 9 cặp đã dùng ở tuần 1, còn 27. Mỗi cột dùng đúng 9 cặp mới. Vậy tổng λ ≤ 27/9 = 3, đúng bằng (9 − 1)/(3 − 1) − 1.
- **Luôn đạt được.** Lấy một tuần hợp lệ bất kỳ cùng mọi bản đổi tên của nó (đổi tên giữ nguyên tuần 1), gán cho mọi bản cùng một trọng số nhỏ. Do tính đối xứng, mọi cặp được phủ như nhau; chọn trọng số để mức phủ bằng 1 thì tổng đạt cận trên.

Nói gọn: LP luôn có một "lịch trung bình" trộn đều mọi tuần có thể, và lịch này dùng hết mọi cặp một cách hoàn hảo. Khoảng cách với nghiệm nguyên thì có thật: với 4-3, liệt kê cả 1 296 cột, LP cho 4,5 (cận 5 tuần), trong khi tối ưu nguyên chỉ là 3 (tối đa 4 tuần).

Hệ quả:

1. Ở nút gốc, column generation không bao giờ chứng minh được vô nghiệm cho instance đã qua tiền kiểm cận đếm. Mọi chứng minh phải đến từ cây rẽ nhánh.
2. Có thể dừng column generation ở nút gốc ngay khi LP chạm cận đếm.
3. Đẳng thức trên là phép thử tính đúng cho mã column generation.

### 5.4. Mở rộng tùy chọn: column generation và branch-and-price

**Bài toán con.** Từ giá đối ngẫu u\_ij của từng cặp, tìm một tuần có tổng u\_ij trên các cặp chung nhóm nhỏ hơn 1, cấm các cặp đã gặp ở tuần 1. Giải bằng tìm kiếm cục bộ trước (dùng chung mã ở mục 2.5, trả về nhiều cột một lần), rồi giải chính xác bằng mô hình cặp một tuần. Ổn định đối ngẫu bằng dual smoothing hoặc box stabilization.

**Rẽ nhánh trên cặp (Ryan–Foster).** Chọn cặp (i, j) có tổng λ phủ nó phân số, gần 0,5 nhất. Nhánh "không gặp" cấm cặp đó trong bài toán con; nhánh "gặp" ép ràng buộc cặp thành đẳng thức. Nếu mọi cặp đã nguyên mà λ còn phân số, giải riêng bài xếp các nhóm vào tuần.

**Cận đếm cục bộ.** Sau các nhánh "không gặp", gọi r\_i là số người mà i còn được phép gặp. Thêm cắt: tổng λ ≤ min theo i của ⌊r\_i / (p − 1)⌋. Ví dụ 4-3: người 1 còn 9 người để gặp, cận 4 tuần thêm; sau nhánh cấm 1-4 còn 8, cận vẫn 4; cấm thêm 1-5 còn 7, cận hạ xuống 3. Đây là cơ chế chính để cận giảm dần trong cây, nên ưu tiên rẽ nhánh quanh cùng một người.

**Các mức triển khai.**

| Mức | Mô tả | Đảm bảo tối ưu |
| --- | --- | --- |
| Price-and-branch | Column generation ở nút gốc, rồi giải MIP trên các cột đã sinh | Không |
| Framework Dantzig–Wolfe có sẵn | Đưa mô hình kèm chỉ định khối theo tuần | Có |
| Branch-and-price tự viết | Tự quản lý cây, dùng solver LP/MIP cho bài chính và bài toán con | Có; tốn công nhất |

**Tiêu chí đi tiếp.** Chỉ làm branch-and-price tự viết khi đạt ít nhất một trong hai điều:

- Price-and-branch tìm được lịch trên instance mà mô hình cặp không tìm được trong cùng thời gian.
- Framework có sẵn đóng được ít nhất một ca vô nghiệm ngoài tiền kiểm, ví dụ 4-3-5.

Không đạt thì dừng ở price-and-branch và báo cáo như một kết quả âm có giải thích; mệnh đề ở mục 5.3 là lời giải thích đó.

### 5.5. Thứ tự làm

1. Mô hình cặp không nhãn nhóm, bắc cầu thêm dần, kèm bản phạt.
2. Bài toán con heuristic, rồi bài toán con chính xác.
3. Price-and-branch; dùng đẳng thức ở mục 5.3 để kiểm tra mã.
4. Quyết định đi tiếp hay dừng theo tiêu chí ở mục 5.4.

## 6. Thực nghiệm

Mỗi cải tiến là một cấu hình có tên, đo riêng so với cấu hình cơ sở của chính hướng đó. Không bật nhiều thay đổi cùng lúc khi chưa đo từng cái.

### 6.1. Giao thức

- Cùng tiền kiểm, cùng timeout chính thức 900 giây, cùng số luồng (mặc định 1), cùng một máy.
- Ghi đủ commit, phiên bản solver, tham số.
- Không gộp số đo từ nhiều máy, không gộp dữ liệu chạy thử với dữ liệu chính thức.
- Chạy nhiều seed, báo cáo median, không báo cáo lần tốt nhất.
- Phân biệt số instance với số lượt chạy; bộ 66 instance của paper NSE và bộ CSPLib có phần trùng.
- **Hai tầng so sánh.** Tầng công bằng: cả ba hướng dùng đúng cùng bộ phá đối xứng. Tầng tốt nhất: mỗi hướng dùng cấu hình mạnh nhất của mình. Hai bảng riêng.
- **Khi so với paper NSE:** paper báo cáo kết quả tốt nhất trên các hoán vị thứ tự ràng buộc. Hoặc tái hiện đúng cách đó, hoặc ghi chú rõ số của dự án là median.
- **Chạy song song và đa luồng** (hai chế độ cùng lúc, cube-and-conquer) báo cáo tách khỏi kết quả một luồng, kèm tổng thời gian CPU.
- **Kiểm tra không mất nghiệm:** mọi quy tắc phá đối xứng phải cho cùng kết luận SAT/UNSAT với cấu hình cơ sở trên bộ instance nhỏ giải được hoàn toàn (mẫu ở mục 7).

### 6.2. Phân tầng instance

Không phải instance nào cũng nói được điều gì về solver. Kết luận chính dựa trên ba tầng cuối.

| Tầng | Mô tả | Ví dụ |
| --- | --- | --- |
| Quyết định bởi tiền kiểm | Cận đếm, cận nhóm | 8-4-11, 2-3-2 |
| Dựng trực tiếp được | Có lịch từ trường hữu hạn hoặc tài liệu | 13-13-14, 8-4-9 |
| Có lịch, cần solver tìm |  | 6-3-8, 6-5-6 |
| Vô nghiệm, cần solver chứng minh |  | 4-3-5 |
| Chưa rõ |  | 6-4-7, 9-4-10, 10-6-7 |

### 6.3. Chỉ số

Chung cho cả ba hướng: số instance SAT, UNSAT, TIMEOUT; median thời gian và PAR-2 (thống nhất có tính thời gian dựng mô hình hay không); performance profile; bộ nhớ cực đại; tỉ lệ lịch qua checker. Với bài tối ưu: khoảng \[L, U\] cuối cùng cho mỗi g-p và nguồn của từng cận.

| Hướng | Chỉ số riêng |
| --- | --- |
| SAT | Số biến, số mệnh đề, dung lượng CNF; proof UNSAT đã kiểm chứng |
| CP | Số lần thất bại, số nhánh |
| ILP | Tổng phạt tốt nhất theo thời gian; số nút; với column generation: số vòng lặp, số cột, tỉ lệ thời gian bài toán con, độ sâu cây cần để cận xuống dưới cận đếm |

### 6.4. Bảng cấu hình

| Hướng | Cấu hình | Nội dung |
| --- | --- | --- |
| SAT | Cơ sở | G, M hai chiều, quy tắc phá đối xứng 1 và 2 |
| SAT | Đủ quy tắc | + cố định nhóm 1 tuần 2, sắp nhóm tự do |
| SAT | Sát cận | + "gặp đúng một lần" khi độ dư bằng 0, + ràng buộc đếm dư thừa |
| SAT | Tìm lịch / chứng minh | Theo mục 2.3 |
| SAT | Phá đối xứng tự động | Chỉ quy tắc 1, phần còn lại để BreakID hoặc satsuma tự tìm |
| CP | Cơ sở | Gán nhóm, global cardinality, quy tắc 1 và 2 |
| CP | AllDifferent | + AllDifferent theo nhóm tuần 1 |
| CP | Đủ quy tắc | + cố định nhóm 1 tuần 2, sắp nhóm tự do |
| CP | Tìm lịch / chứng minh | Theo mục 2.3, với bốn chiến lược ở mục 4.4 |
| ILP | Mô hình cặp | Mô hình cặp không nhãn nhóm, bản phạt |
| ILP | Price-and-branch | Column generation ở nút gốc rồi MIP |

## 7. Kiểm chứng nhỏ đã chạy

Các quyết định trong tài liệu đã được kiểm tính đúng trên instance nhỏ: không quy tắc nào làm mất nghiệm, và cận LP khớp mệnh đề ở mục 5.3. Công cụ là script Python thuần (tìm kiếm DFS gán theo tuần rồi theo người, không lan truyền nâng cao; LP bằng HiGHS qua SciPy), chạy một lần, giới hạn 40 giây mỗi lượt. Đây không phải benchmark và không nói lên hiệu năng trên solver thật.

### 7.1. Số lịch còn lại sau phá đối xứng

Đếm đầy đủ. Cột đầu chỉ dùng quy tắc 1 và 2; mỗi cột sau thêm một quy tắc vào cột đầu; cột cuối dùng cả năm. Mọi cấu hình đều giữ ít nhất một lịch.

| Instance | Quy tắc 1, 2 | + sắp nhóm tự do | + sắp tuần | + cố định nhóm 1 tuần 2 | Cả năm |
| --- | --- | --- | --- | --- | --- |
| 4-2-4 | 219 648 | 27 456 | 36 608 | 36 608 | 2 288 |
| 3-3-4 | 72 | 72 | 12 | 8 | 4 |
| 4-3-4 | 106 272 | 106 272 | 17 712 | 3 936 | 1 968 |
| 4-4-3 | 331 776 | 331 776 | 165 888 | 5 184 | 5 184 |

Sắp nhóm tự do chỉ có tác dụng khi g − p ≥ 2, đúng như lý thuyết: 4-3 và 4-4 không đổi.

### 7.2. Cùng kết luận, số nút tìm kiếm

| Instance | Kết luận | Quy tắc 1, 2 | + sắp nhóm tự do | + sắp tuần | + cố định nhóm 1 tuần 2 | Cả năm |
| --- | --- | --- | --- | --- | --- | --- |
| 4-3-5 | UNSAT | 7 432 520 | 7 432 520 | 1 545 464 | 256 230 | 143 594 |
| 6-3-6 | SAT | 15 779 194 | 596 147 | 7 986 201 | 15 779 194 | 386 181 |
| 6-4-5 | SAT | 1 079 984 | 711 499 | 1 079 984 | 173 808 | 115 001 |
| 5-3-7 | SAT | quá 40 giây | 27 749 076 | quá 40 giây | quá 40 giây | 14 366 929 |
| 6-2-11 | SAT | 506 | 388 | quá 40 giây | 506 | 17 810 |

- Ca vô nghiệm 4-3-5: cả năm quy tắc giảm khoảng 50 lần số nút so với chỉ quy tắc 1, 2.
- 6-2-11: sắp tuần làm hại việc tìm lịch với thứ tự tìm kiếm cố định. Đây là lý do tách hai chế độ chạy.
- 6-3-7: không cấu hình nào xong trong 40 giây, nên không có kết luận từ script này.

### 7.3. Cận LP của column generation

Liệt kê toàn bộ cột.

| g-p | Số cột | LP | (n−1)/(p−1) − 1 | LP + cố định nhóm 1 tuần 2 | Tối ưu nguyên |
| --- | --- | --- | --- | --- | --- |
| 3-2 | 8 | 4,0 | 4,0 | 4,0 | 4 |
| 4-2 | 60 | 6,0 | 6,0 | 6,0 | 6 |
| 3-3 | 36 | 3,0 | 3,0 | 3,0 | 3 |
| 5-2 | 544 | 8,0 | 8,0 | 8,0 | 8 |
| 4-3 | 1 296 | 4,5 | 4,5 | 4,5 | 3 |
| 4-4 | 13 824 | 4,0 | 4,0 | 4,0 | chưa chạy |

### 7.4. Dựng trực tiếp

Các lịch sau đã qua checker ba điều kiện: 13-13-14, 11-11-12, 9-9-10, 8-8-9, 4-4-5, 8-4-9, 9-4-9, 9-3-10, 7-3-7, 5-3-5, 16-4-17.

## 8. Giới hạn và điểm chưa kiểm chứng

Hiệu năng thật của thiết kế chưa được đo: môi trường kiểm chứng không có Kissat, Gurobi hay CP Optimizer.

- **ILP:** LP của cả mô hình cặp lẫn column generation đều không chặt hơn cận đếm; bài toán con của column generation là NP-hard, hội tụ chậm, nhiều solver không có branch-and-price sẵn.
- **Kết quả Kirkman và gần-Kirkman** cho p = 3 (7-3-10, 9-3-12, 10-3-13) được nêu theo kiến thức nền của lý thuyết thiết kế tổ hợp; cần đối chiếu nguồn trước khi đưa vào báo cáo.
- **Trạng thái của 6-4-7, 9-4-10, 10-6-7** chưa xác định.
- **Đo trên script nhỏ:** số nút ở mục 7 phụ thuộc thứ tự tìm kiếm cố định; solver CDCL có restart có thể phản ứng khác với cùng một ràng buộc.

## Nguồn tham khảo

- Kieu, Nguyen, To. [An efficient SAT encoding for solving the Social Golfer Problem](https://www.rairo-ro.org/articles/ro/pdf/2026/01/ro250245.pdf). RAIRO-Oper. Res. 60 (2026) 173–199.
- Triska, Musliu. [An improved SAT formulation for the social golfer problem](https://www.metalevel.at/sgpsat.pdf). Ann. Oper. Res. 194 (2012).
- Triska. [Solution Methods for the Social Golfer Problem](https://www.metalevel.at/mst.pdf) (luận văn).
- Triska, Musliu. [An effective greedy heuristic for the Social Golfer Problem](https://www.metalevel.at/sgpgreedy.pdf).
- Gent, Lynce. [A SAT encoding for the social golfer problem](https://homepages.dcc.ufmg.br/~nvieira/cursos/asi/SAT/sat2.pdf).
- Lardeux, Monfroy, Crawford, Soto. [Set constraint model and automated encoding into SAT](https://link.springer.com/article/10.1007/s10479-015-1914-5). Ann. Oper. Res. 235 (2015).
- Liu, Löffler, Hofstedt. [Solving the Social Golfers Problems by Constraint Programming in Sequential and Parallel](https://www.scitepress.org/Papers/2019/72523/72523.pdf). ICAART 2019.
- Dotú, Van Hentenryck. [Scheduling Social Golfers Locally](https://www.sciweavers.org/node/120727). CPAIOR 2005.
- Anders, Brenner, Rattan. [Satsuma: Structure-based Symmetry Breaking in SAT](https://jair.org/index.php/jair/article/view/18744). JAIR 85 (2026).
- Devriendt, Bogaerts, Bruynooghe, Denecker. [Improved Static Symmetry Breaking for SAT](https://link.springer.com/10.1007/978-3-319-40970-2_8) (BreakID). SAT 2016.
- Kirchweger, Xia, Peitl, Szeider. [Smart Cubing for Graph Search](https://arxiv.org/pdf/2501.17201) (SAT Modulo Symmetries, cube-and-conquer).
