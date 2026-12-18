# TrackpadPlus

โปรแกรมเสริมในถาดระบบสำหรับ Apple Magic Trackpad บน Windows 11 ใช้คู่กับไดรเวอร์
[MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows)
ใช้กับทัชแพดโน้ตบุ๊กแบบ Precision Touchpad ได้ด้วยโดยไม่ต้องลงไดรเวอร์ (ทดสอบแล้วกับทัชแพด ASUS)
แต่การแสดงแบตเตอรี่ใช้ได้กับ Magic Trackpad เท่านั้น

English: see [release-docs/README-EN.txt](release-docs/README-EN.txt)

## สิ่งที่ต้องมี
- Windows 10 หรือ 11 แบบ 64-bit
- Apple Magic Trackpad 2 หรือรุ่น USB-C หรือทัชแพดโน้ตบุ๊กแบบ Precision Touchpad
- (เฉพาะ Magic Trackpad) ไดรเวอร์ [MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows)
- (เฉพาะ Magic Trackpad) ต้องไม่มี Magic Utilities ติดตั้งอยู่ (ใช้ร่วมกันไม่ได้)

## ฟีเจอร์
- **มุมมองนิ้วสด**: ดูตำแหน่งนิ้ว เส้นทางการลาก การคลิก และจำนวนรายงานต่อวินาที
- **Gesture กำหนดเอง**: ปัด 3 และ 4 นิ้ว (ขึ้น ลง ซ้าย ขวา) และแตะ 3 และ 4 นิ้ว ผูกกับคำสั่งได้
  - `keys:Ctrl+Win+Right`: กดปุ่มลัด (ใช้ชื่อปุ่มตาม System.Windows.Forms.Keys ร่วมกับ Ctrl/Alt/Shift/Win)
  - `mouse:Middle`: คลิกกลาง (Left, Right, Middle)
  - `run:notepad.exe`: เปิดโปรแกรม ไฟล์ URL หรือลิงก์ `ms-settings:`
- **ลากด้วยสามนิ้ว (three finger drag)**: วาง 3 นิ้วแล้วลาก = กดเมาส์ซ้ายค้างแล้วลาก ยกนิ้วแล้วปุ่มยังค้างอยู่ 0.5 วินาที
  (ปรับได้ 0–2 วินาที) วาง 3 นิ้วกลับมาภายในเวลานั้นเพื่อลากต่อ หรือกดคลิกเพื่อปล่อยทันที
  เปิดปิดได้จากเมนูในถาดหรือหน้าตั้งค่า ปรับความเร็วได้ ขณะเปิดอยู่ การปัด 3 นิ้วของโปรแกรมจะถูกปิด
  (ให้ตั้ง Three-finger gestures › Swipes ของ Windows เป็น Nothing ด้วย)
- **แบตเตอรี่ในถาด**: ไอคอนมีแถบแบต และแจ้งเตือนเมื่อแบตต่ำ
- **เคอร์เซอร์และการเลื่อน**: ความเร็วเคอร์เซอร์ แตะเพื่อคลิก แตะสองนิ้วคลิกขวา ลากสองนิ้วเลื่อน
  ถ่างนิ้วย่อขยาย กลับทิศการเลื่อน (ใช้ค่าเดียวกับ Settings › Touchpad ของ Windows)

## หมายเหตุ
Windows มี gesture 3 และ 4 นิ้วของตัวเองอยู่แล้ว ถ้าจะใช้ของ TrackpadPlus อย่างเดียว
ให้ตั้ง gesture 3 และ 4 นิ้วใน Settings › Bluetooth & devices › Touchpad เป็น "Nothing"

## ติดตั้ง
เปิด `dist\TrackpadPlus-Setup-1.1.0.exe` โปรแกรมจะติดตั้งเฉพาะผู้ใช้ที่ `%LOCALAPPDATA%\Programs\TrackpadPlus`
โดยไม่ต้องใช้สิทธิ์ admin สร้างทางลัดใน Start menu (เลือกให้สร้างบนเดสก์ท็อปหรือให้เปิดพร้อม Windows ได้)
และขึ้นในรายการ Settings › Apps ซึ่งใช้ถอนการติดตั้งได้

- ติดตั้งแบบเงียบ: `TrackpadPlus-Setup-1.1.0.exe /quiet`
- ถอนแบบเงียบ: `"%LOCALAPPDATA%\Programs\TrackpadPlus\uninstall.exe" /uninstall /quiet`
  (แบบเงียบจะเก็บไฟล์ตั้งค่าไว้ ถ้าถอนผ่านหน้าจอจะมีถามว่าจะลบไฟล์ตั้งค่าด้วยไหม)

ไฟล์ติดตั้งไม่ได้เซ็นชื่อดิจิทัล เครื่องอื่นอาจขึ้นหน้าเตือนของ SmartScreen
ให้กด "More info" แล้วกด "Run anyway"

## ความเป็นส่วนตัว
ไม่ส่งข้อมูลออกนอกเครื่องและไม่ต่ออินเทอร์เน็ต เก็บแค่ไฟล์ตั้งค่าและ log ไว้ที่ `%APPDATA%\TrackpadPlus\`

## Build
ไม่ต้องติดตั้ง SDK เพราะใช้ตัวคอมไพเลอร์ C# ที่มากับ Windows (.NET Framework 4.8):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

ได้ไฟล์ `bin\TrackpadPlus.exe`, ไฟล์ติดตั้ง `dist\TrackpadPlus-Setup-1.1.0.exe`
และโฟลเดอร์ `release\` สำหรับแจก (ไฟล์ติดตั้ง คู่มือไทยและอังกฤษ LICENSE ค่า SHA-256
ไฟล์ zip และข้อความสำหรับหน้า GitHub Release) ถ้าใส่ `--live` ตอนเปิด จะเปิดหน้ามุมมองนิ้วสดทันที

ไฟล์ตั้งค่าและ log อยู่ที่ `%APPDATA%\TrackpadPlus\`

## แพ็กเกจ Microsoft Store (MSIX)
```powershell
powershell -ExecutionPolicy Bypass -File build-msix.ps1
```
ได้ไฟล์ `dist\TrackpadPlus-<version>.msix` ที่ยังไม่ได้เซ็น (Store เซ็นให้ตอนผ่านการตรวจ)
- ใส่ค่า Product identity จาก Partner Center ใน `store\identity.ps1` ก่อน build ตัวที่จะส่งจริง
- ต้องมี `makeappx.exe` และ `makepri.exe` จาก Windows SDK หรือจากแพ็กเกจ NuGet
  `Microsoft.Windows.SDK.BuildTools` ที่แตกไว้ใน `tools\sdk-buildtools`
- ทดสอบในเครื่อง: เปิด Developer Mode แล้วใส่ `-RegisterForTest`
- ไอคอนของ Store สร้างด้วย `assets\make-store-assets.ps1`
- ร่างหน้าร้านและข้อความถึงผู้ตรวจอยู่ใน [store/listing.md](store/listing.md) นโยบายความเป็นส่วนตัวอยู่ใน [PRIVACY.md](PRIVACY.md)

## เครดิตและลิขสิทธิ์
- ไดรเวอร์ทัชแพด: [MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows) โดย Vito Plantamura (โปรเจกต์แยก ไม่ได้รวมมาในโปรแกรมนี้)
- TrackpadPlus เผยแพร่ภายใต้ [MIT License](LICENSE)
- ไม่ได้เกี่ยวข้องกับ ไม่ได้รับรองโดย และไม่ได้รับการสนับสนุนจาก Apple Inc. "Apple" และ "Magic Trackpad" เป็นเครื่องหมายการค้าของ Apple Inc.
