---
type: Knowledge Entry
title: "防火門窗法規封裝"
---

# 防火門窗法規封裝

> ⚠️ 本條目已完成「知識結構與技術契約」，尚未完成全表逐條法源核對。附圖與轉錄資料均為 `[Secondary]`；目前只能用於研究、分類與 RevitMCP 原型，不能直接輸出法規 PASS/FAIL，也不能自動放置或替換門窗。

## 核心答案

一項做過幾次、開始看見共通性與差異性、又值得長期重複利用的工作，適合被封裝。但封裝的目標不是「以後不必再思考」，而是讓團隊不必再重做資料搜尋、概念命名、差異比較與來源追溯；個案判斷仍要保留。

建築門窗尤其適合，因為表面上最後只剩幾個選項，水面下卻同時有：

- 法令：哪一種空間關係會觸發哪一種防火設備。
- 性能：防火時效、阻熱性、遮煙、常開／常閉、自動關閉等不能混成一個等級字串。
- 幾何：門寬、門高、門扇、框料、五金與完成面如何影響真正淨寬。
- 五金：逃生方向、門弓器、順位器、推桿、鎖具與門扇型式之間的相容性。
- 材料與細部：鋼、鋁、木、玻璃、填縫、防水與牆體收頭。
- 採購與成本：型錄型號、認證範圍、標單項目與單價分析。
- BIM：房間、牆、區劃、動線、門窗族與來源證據的資料關係。

因此，最後的技術形式不應只是一張總表，也不應把法規硬寫在 Revit API 程式碼裡；應是一組可版本化、可追溯、可驗證的知識產物。

## 從模糊經驗到可執行封裝

| 階段 | 要回答的問題 | 產物 | 完成判準 |
|---|---|---|---|
| 1. 定義重複決策 | 每次到底在重做哪個判斷？ | 決策句與輸入／輸出邊界 | 能用一句話說明，不以軟體功能代替問題定義 |
| 2. 建立來源地圖 | 法規、函釋、型錄、細部、標單各回答什麼？ | source inventory | 每個主張可指回來源與版本 |
| 3. 建立差異軸 | 哪些是真正影響選擇的共通／差異？ | ontology 與 controlled vocabulary | 同義詞可歸一，不同概念不被合併 |
| 4. 拆成規則原子 | 什麼條件觸發什麼要求？ | requirement atoms | 一筆規則只有一組適用條件、要求與證據 |
| 5. 分離穩定與易變內容 | 哪些概念穩定、哪些法規／產品會改？ | schema + versioned rule pack | 改法規資料不用重編譯核心程式 |
| 6. 接到模型事實 | 軟體能否取得規則所需事實？ | BIM fact contract | 每個規則 predicate 都有資料來源或明確缺值 |
| 7. 設計失敗模式 | 不確定、衝突、缺資料時怎麼辦？ | WARNING／人工決策閘門 | 不會用猜測補值，也不會無證據寫模型 |
| 8. 逐步自動化 | 先讀、再標、再建議、最後才寫 | audit → preview → place | 寫入前有可審核 diff、來源與回復路徑 |

這個順序很重要：先寫 API 參數，通常只會把當下對問題的一知半解凍結進程式碼；先建立差異軸，才能知道哪些參數真的穩定。

## 門窗知識應拆成四個相連的封裝

本次先完成第一個封裝，另外三個保留為後續獨立條目，避免一支 skill 變成不可維護的百科全書。

| 封裝 | 核心問題 | 適合的技術形式 | 本次狀態 |
|---|---|---|---|
| 法規與空間關係 | 這個邊界上的開口需要什麼性能？ | source-controlled rule pack | 已建立 schema、歷史快照與 Revit 契約；規則待逐條查證 |
| 五金相容性 | 這種門的功能與使用情境需要哪些五金？ | component compatibility graph / BOM rules | 尚未建立 |
| 材料與細部 | 門窗、牆體、框料、防水與完成面如何交接？ | detail pattern library + condition matrix | 尚未建立 |
| 產品與成本 | 哪個產品／認證／標單項目可滿足要求？ | product catalog adapter + cost mapping | 尚未建立；第三方資料不進本 repo |

## 為什麼主索引不是「房間名稱」，而是「邊界關係」

門不是房間的單一屬性，而是兩個空間、空間與室外、或空間與豎向貫穿區之間的一條邊。即使都叫「梯廳」，它可能連到一般走廊、特別安全梯、昇降機間、戶外或另一防火區劃，要求不必相同。

因此 RevitMCP 不能採用這種脆弱規則：

```text
房間名稱包含「安全梯」 → 放置某一扇防火門
```

應改為先取得可檢查的模型事實：

```text
OpeningContext =
  from_space_role
  + to_space_role
  + boundary_role
  + fire_compartment_relation
  + circulation_role
  + building/level conditions
  + opening geometry
```

規則引擎輸出的是 `OpeningRequirement`，不是 Revit family 名稱。族類比對屬於下一層：

```text
Model facts
  → applicable verified rules
  → merged OpeningRequirement
  → candidate family types
  → preview / unresolved conflicts
  → human confirmation
  → Revit transaction
```

## 原始圖表如何進入知識庫

![2021 防火門窗檢核表](fire-rated-opening-knowledge-packaging/assets/fire-door-window-checklist-2021-05-29.png)

這張表的價值是「已經做過一次分類思考」，不是「天然就是現行法規資料庫」。它揭露了至少九個有用欄位：位置、開口種類、性能等級、防火時效、阻熱性、遮煙、門寬、開啟狀態、法源與備註。但它也有兩種不能擅自解讀的資訊；另原圖對角線格已由原作者於 2026-08-25 補充確認為「無」：

- 空白格：可能是未要求、未整理或不適用。
- 合併儲存格：可能代表多列共用同一值，轉錄時仍需標記來源列關係。

因此本條目保留兩個版本：

- [人工轉錄與判讀限制](fire-rated-opening-knowledge-packaging/references/source-snapshot.md)：讓人快速閱讀。
- [歷史快照 JSON](fire-rated-opening-knowledge-packaging/references/fire-opening-rule-pack.snapshot-2021.json)：讓程式取得原始欄位；所有規則均鎖為 `secondary-unverified`。

原圖檔顯示的修訂日期為 2021-05-29；本次於 2026-08-25 收錄。此日期差本身就是版本控制需求，而不是可忽略的備註。

## 應抽取哪些 API 變數

### 穩定識別層

| 類別 | 建議欄位 | 說明 |
|---|---|---|
| 專案 | `jurisdiction`, `code_as_of`, `building_use_groups` | 法域、法規適用日與用途條件 |
| 樓層 | `level_role`, `is_refuge_level`, `is_underground`, `is_high_rise_scope` | 不以樓層名稱猜測法律角色 |
| 空間 | `space_role`, `occupancy_group`, `fire_compartment_id`, `smoke_compartment_id` | 房名只作分類提示，分類結果需可覆核 |
| 邊界 | `from_space_id`, `to_space_id`, `boundary_role`, `is_exterior`, `separates_fire_compartments` | 門窗規則的主要索引 |
| 開口 | `opening_role`, `opening_category`, `host_boundary_id`, `clear_width_mm`, `operation_mode` | 現況事實，不混入法規要求 |

### 規則輸出層

| 類別 | 建議欄位 | 說明 |
|---|---|---|
| 性能 | `required_fire_rating_minutes`, `required_insulation_minutes`, `smoke_control_requirement` | 分欄保存，不能只存 `60A` |
| 操作 | `required_operation_mode`, `self_closing_requirement` | 常開／常閉與自動關閉分開 |
| 尺寸 | `required_clear_width_mm`, `measurement_basis` | 數值必須帶量測基準 |
| 證據 | `rule_ids`, `source_refs`, `source_version`, `verification_status` | 讓每個建議都能回到條文 |
| 人工決策 | `override_status`, `override_reason`, `approved_by`, `approved_at` | 不把專業判斷藏在 family 名稱裡 |

完整欄位、predicate 結構、結果格式與 Revit 寫入閘門見 [RevitMCP rule contract](fire-rated-opening-knowledge-packaging/references/rule-contract.md)。

## 技術產物的分層

| 檔案／產物 | 真實用途 | 是否可直接做法規判定 |
|---|---|---:|
| 原始 PNG | 保存人類整理的歷史證據 | 否 |
| `source-snapshot.md` | 顯示人工轉錄與不確定處 | 否 |
| `*.snapshot-2021.json` | 程式可讀的歷史資料 | 否，資料層已鎖定 |
| `*.schema.json` | 固定資料結構與狀態欄位 | 否，schema 不等於規則正確 |
| `validate_rule_pack.py` | 檢查 id、狀態與自動化閘門 | 否，只驗結構與安全不變量 |
| 未來 `*.verified.json` | 逐條法源核對後的 requirement atoms | 僅 `reviewed/approved` 可供判定；寫入仍需人工確認 |
| RevitMCP adapter | 把 Revit 元素轉為 facts，再顯示候選與差異 | 依輸入 rule pack 狀態而定 |

## 規劃設計階段的實作順序

### 第 0 階段：來源封存

保存原圖、版本日期、hash、轉錄與待查證清單。這一步已完成。

### 第 1 階段：唯讀盤點

RevitMCP 只讀取 Rooms、Walls、Doors、Windows、Levels 與必要參數，輸出：

- 無法分類的房間／邊界。
- 已有門窗但缺少性能資料的開口。
- 可能命中規則但來源尚未核准的 WARNING。

### 第 2 階段：需求標註

把 `OpeningRequirement` 寫入暫存報告或 preview，不放置元素。使用者可逐筆確認空間角色、邊界角色與適用規則。

### 第 3 階段：族類候選比對

以族類型的性能 metadata 比對需求，輸出「可用、缺資料、不符合、無候選」四類。法規規則與廠牌／family mapping 分開維護。

### 第 4 階段：受控放置或替換

只處理已核准規則與已確認候選；先顯示 element id、變更前後 type、rule id 與原因，再由使用者確認 Transaction。重跑時應以 rule id／opening id 保持冪等，不能重複放門。

## 一個安全的示範

假設模型中有一扇門位於「某梯間」與「某走廊」之間，但目前只知道房間名稱；建築用途、梯別、樓層角色與區劃關係都未分類。

錯誤的封裝會直接依名稱指派一種防火門。正確輸出應是：

```text
WARNING — 尚不能形成 OpeningRequirement
已知：from/to room ids、門 id、房名文字
缺少：space_role、stair_type、boundary_role、code_as_of、已核准 rule atom
動作：列入 preview，不改模型
```

這不是「自動化失敗」，而是封裝成功地保存了判斷邊界。

## 常見陷阱

- 把 `60A`、`60B` 當成門型名稱，而沒有拆成時效、阻熱、遮煙等性能維度。
- 把房間名稱當法律事實；同名空間在不同建築、樓層與邊界可能不同。
- 把圖表空白或合併格直接轉成 `false`；原圖對角線格雖已確認為「無」，仍只代表 2021 快照語意，不代表現行法必然無要求。
- 把法規條件、產品型號與 Revit family type 寫在同一張表，導致任何一層改版都牽動全部。
- 只保存結論，不保存條號、款次、版本、原文片段與查證人。
- 第一版就做自動放置，跳過唯讀 audit 與 preview。

## 官方來源盤點

現行條文與沿革應由國土管理署「建築技術規則」官方頁面重新取得；該頁顯示 2026-02-23 又有修正命令，足以證明 2021 圖表不能直接視為現行版。第一輪逐列對照已整理在 [2021 檢核表與現行條文對照](fire-rated-opening-knowledge-packaging/references/current-law-crosswalk-2026-08-25.md)，但該對照仍不是建管核准，也沒有解鎖歷史快照的自動化。另有國土管理署函釋直接討論昇降機間、昇降機道與管道間維修門遮煙性能，顯示單靠一張矩陣仍不足以涵蓋例外與認定。

本次只確認來源入口與少數函釋頁存在，沒有把全表數字升級為 `[Verified]`。

## To Verify

- [x] 完成第一輪逐列條、項、款對照；結果與限制見 [現行條文對照參考檔](fire-rated-opening-knowledge-packaging/references/current-law-crosswalk-2026-08-25.md)。
- [ ] 取得案件所在地、建照／變更日期及外部法源，複核地方審查、消防設備、台電與無障礙雙軌。
- [ ] 由建築師或當地建管處確認圖表中超出單一條文可直接決定的灰區，再把通過的原子規則升級為可執行 rule pack。
- [x] 原作者已於 2026-08-25 確認原圖對角線格代表「無」；人讀版快照已改用 `無`，JSON 仍保留 `diagonal_fields` 作為原圖視覺來源欄位。
- [ ] 核對常開／常閉、遮煙、自動關閉是否為不同法規屬性；原表符號不足以完成語意映射。
- [ ] 查證台電配電場所之正式規範名稱、版本與適用條件；原圖只寫「台電新配5」。
- [ ] 建立硬體相容性、材料細部與產品／標單三個獨立封裝；本次只完成法規—空間—BIM 契約。
- [ ] 在 RevitMCP 實作前，確認 shared parameters、Extensible Storage 或外部資料庫的資料主權與升版策略。

## Related Skills

- [smoke-exhaust-review](../排煙窗法規檢討/smoke-exhaust-review/SKILL.md) — 排煙窗與防排煙雙軌檢討，不由本條目取代。
- [accessible-door-clear-width](../../無障礙設計/無障礙出入口門淨寬實務陷阱/accessible-door-clear-width/SKILL.md) — 門淨寬還要另走無障礙量測與檢核軌。
- [uncertainty-and-source-control](../../../建築顧問方法論/不確定性標示與來源管控/uncertainty-and-source-control/SKILL.md) — 數字、來源與 WARNING／ERROR 閘門。
