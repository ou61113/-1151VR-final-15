迷因貓密室 復古風素材包
========================

Models/          11 個低多邊形模型（.obj + .mtl）
Models/Textures/ 16 張貼圖（.png）
Scripts/         FloatAndSpin.cs（星星飄浮旋轉）、Billboard.cs（迷因圖片面向鏡頭）
Preview.png      所有模型與貼圖預覽

匯入方式：把整個 MemeCatRoomAssets 資料夾拖進 Unity 的 Assets。
貼圖要保持在 Models/Textures 裡，Unity 才會自動配到模型上。

復古畫面設定：
1. 選取 Textures 裡全部 png → Inspector 的 Filter Mode 改 Point (no filter)、Compression 改 None → Apply
2. wood_wall、floor_checker 做成材質後，Tiling 設 (5,2) / (10,10)，貼到牆壁 Cube 和地板 Plane
3. 迷因貓：Quad 貼上迷因貓圖片（材質 Shader 用 Unlit/Transparent Cutout 或 Sprites/Default），掛 Billboard.cs
4. CatMarker 放在每隻貓頭上方約 0.5 公尺，掛 FloatAndSpin.cs
