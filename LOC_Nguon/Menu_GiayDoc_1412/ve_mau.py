from trang import *
SON='#B0302A'
mau = [
 ('vo', 'tờ giấy chép lời thầy', "<b>Chép vội lời ông thầy</b>\n\n— Dán lại hai cái chén dưới hầm. Keo ở cửa hàng.\n— Chén trên phòng thờ đem xuống, đặt chỗ thứ ba.\n— Bát cháo bưng xuống bàn thờ dưới hầm.\n— Giữ hương linh cữu đến sáng.\n— Tối mai phải xong, trước giờ Tý. Sang tháng bảy là không kịp.\n— Ông ấy gửi đồ sang. Làm đúng như trong giấy.\n— Không mở hũ.\n\n<i>Ông ấy biết cả bát cháo.</i>", 1, 1),
 ('so_me', 'sổ thu chi 2002', "Tháng 8\n\n1/8      Thuốc con Nhím ...................... 95.000\n2/8      Bác sĩ sang bó bột ................. 150.000\n3/8      Chợ ....................................... 40.000\n\n<size=23><i>4/8      Ứng cho thằng Phong ....... 1.980.000</i></size>", 3, 3),
 ('bo', 'sổ của bố', "<size=15><color=#8A7A68>13</color></size>\n\n<i>Thầy bảo nó tự về. Vứt nó đi là nó lấy hết. Thầy nói đúng.</i>", 14, 30),
 ('sach', 'quyển sách', "<b>CẦU SIÊU CHO VONG KHÔNG NƠI NƯƠNG TỰA</b>\n\n1. Bày lễ như lễ cúng cô hồn, đặt nơi vong trú.\n2. Bày nước cho người trong nhà, đủ người, kể cả người đã khuất.\n3. Thắp nhang, khấn xin vong nhận lễ, bỏ oán, đi đường mình.\n4. <u>Hóa giấy trấn: những giấy niêm, giấy yểm giữ vong ở lại phải đem đốt cả, để vong không còn bị buộc.</u>\n      <i><color=#5A5048>giấy niêm trên hũ?</color></i>\n5. <u>Mở nơi vong trú — cửa, khám, hũ, tiểu — để vong đi. Không đóng lại, không niêm lại.</u>\n      <i><color=#5A5048>Ông ấy bảo không bao giờ được mở hũ. Không mở thì tiễn bằng cách nào?</color></i>\n6. Rắc gạo muối theo đường ra.", 2, 2),
 ('dau', 'giấy gói cũ', f"<i>Giấy dầu nâu, đã giòn. Buộc lạt tre, thắt nút chéo.</i>\n\nMực son:\n<color={SON}><b>Gia chủ Trần Quang Vũ</b></color>\n\n<i>Đặt cạnh tờ giấy gói tối nay:</i>\n<color={SON}><b>Gia chủ Trần Hoài Khôi</b></color>\n\nCùng một kiểu nút.\nCùng một nét chữ.\n\n<i>Mở hết tờ giấy cũ ra, một mảnh giấy học trò gấp tư rơi xuống.</i>", 1, 3),
 ('vo_me', 'giấy gói cũ', "<i>Giấy học trò xé từ vở. Bút bi, chữ mẹ nhỏ, đều.</i>\n\n4/8\n\nKhôi,\n\nMẹ không biết con có về không. Nếu con đọc được cái này thì chắc bố mẹ không về được nữa.\n\nCái giấy gói này mẹ giữ từ hồi năm 96. Mẹ cũng không biết giữ để làm gì, chỉ thấy không yên.\n\nMai bố mẹ lên chỗ thầy. Mẹ thấy không ổn, bố cũng thấy. Nhưng em con thế này rồi, không còn cách nào khác.", 2, 3),
 ('do', 'văn khấn', f"<color={SON}><b>Văn khấn</b>\n\n1. Hôm nay ngày cuối tháng sáu, tại nhà họ Trần, con là Trần Hoài Khôi thắp nén nhang, bày mâm lễ mọn.\n\n2. Kính mời vong linh không tên không họ đang ngự nơi đây về nhận lễ.\n\n3. Có cháo loãng, gạo muối, mía, nước sạch năm chén. Xin vong chứng giám.</color>", 1, 2),
]
mau.append(('do2',)+mau[-1][1:])
ims = []
for i, (k, ten, nd, so, tong) in enumerate(mau):
    im = man(k, nd, ten, so, tong); im.save(f'mau_{i}_{k}.png'); ims.append(im)

man_khac('bua','lá bùa của thầy','Lá bùa giấy vàng chữ son, trong gói hàng. Để niêm miệng hũ.').save('mau_8_bua.png')
man_khac('the','chùm chìa khóa','Một chùm chìa khóa lạ và cái khóa treo to. Lấy trong két sắt phòng bố mẹ.').save('mau_9_the.png')
