# LINE 法規經驗整理器（WPF MVP）

這是將 LINE 群組 TXT 匯入本機、整理跨日主題、搜尋法規來源並產生知識卡片草稿的桌面工具原型。

## 目前功能

- 匯入一個或多個 LINE 匯出的 TXT 檔。
- 保留來源檔案、原始行號、時間、發話者與多行訊息。
- 以本機 JSON 工作區保存資料，原始 LINE 內容不會寫入 repository。
- 關鍵字搜尋與主題篩選。
- 將選取訊息建立為跨日主題。
- 以 AnySearch CLI 搜尋法規相關來源。
- 以本機已登入的 Codex CLI 或 Claude Code CLI 產生整理草稿。
- 儲存查證狀態、查證日期、來源網址與證據訊息。

## 執行

```powershell
dotnet run --project .\LineKnowledgeManager.csproj
```

工作區資料會放在使用者的 Local Application Data 目錄，不會回寫到此 repository。

## AI 提供者

介面透過本機 CLI 呼叫 AI，不保存 ChatGPT 或 Claude 密碼：

- Codex：先在終端機完成 `codex` 的 ChatGPT 登入。
- Claude：先在終端機完成 `claude` 的 Claude.ai 登入。

若 CLI 尚未登入，應用程式會顯示錯誤並保留本機整理功能。

## 隱私與查證

AI 只會在使用者按下「產生草稿」後收到選取的訊息。法規搜尋與 AI 整理分開；AI 輸出不能取代全國法規資料庫、主管機關函釋或地方建管機關的正式確認。
