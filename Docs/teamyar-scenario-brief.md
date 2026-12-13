# Silo to TeamYar API Integration Specification & Operational Scenarios

## 1. Core Architectural & Protocol Principles

- **Batch-Based Tracking (Indivisible Batches):**
  - Products in TeamYar are identified by unique enterprise-level Batch Numbers (`productSerial`).
  - Individual items do not carry unique serial numbers; RFID tags map directly to a batch/serial number.
  - Batches are indivisible in operations—they are transferred, registered, or consumed in their entirety.

- **Queueing & Idempotency Rules:**
  - **Sender-Side Queueing:** The sending system maintains and manages its retry queue. The receiving system processes requests synchronously without maintaining incoming queues.
  - **Request Idempotency (`commandUniqueId`):** Every HTTP POST payload carries a unique GUID (`commandUniqueId`). If a request is re-sent due to network disruption and was previously processed, the receiving system returns HTTP 409 (Conflict). The sender interprets HTTP 409 as a successful execution and clears the item from its queue.
  - **Historical Response Querying:** The endpoint `GetRequestResponse` allows querying historical responses by `commandUniqueId` to prevent duplicate processing.

- **Stable Sales Document Reference:**
  - The persistent identifier for sales transactions across both platforms is the **Sales Authorization Code (`salesDocumentCode` / `documentCode`)**.
  - Converting a sales authorization to a delivery receipt or sales invoice in TeamYar does not alter this master identifier, ensuring reference stability throughout the dispatch workflow.

- **Physical Movements vs. ERP Edits:**
  - Scans recorded by Silo (RFID gates/handhelds) reflect physical reality and cannot be overwritten or deleted by subsequent ERP edits.
  - If a document is edited after physical inventory movement, a Return-to-Warehouse document must first be issued in TeamYar and transmitted via `DocumentForGeneral` to reverse the physical movement in Silo before creating a new document.

---

## 2. Web Service Endpoints Provided by Silo (`TeamYarController`)

Silo exposes 10 RESTful HTTP POST endpoints under `{BaseUrl}/RfidCore/v3/TeamYar/{ActionName}` accepting camelCase JSON payloads:

1. **`SaveTag`**: Receives batch definitions, initial quantities (primary/secondary), warehouse codes, and print layout parameters when a draft receiving voucher is issued in TeamYar.
2. **`UpdateTagCount`**: Updates primary (`originalCount`) and secondary (`subCount`) quantities or unit descriptions without re-issuing batch identifiers.
3. **`VerifyLocate`**: Receives final verification from TeamYar once the warehouse keeper confirms physical inventory relocations.
4. **`SerialConsumption`**: Receives direct batch consumption notifications initiated in TeamYar, updating batch status to "Used".
5. **`DocumentForSales`**: Receives Sales Authorization documents (supports `opType`: 1=Save, 2=Update, 3=Revoke) including header parameters and line item arrays.
6. **`RevokeTags`**: Processes batch revocation requests accompanied by document codes and reason descriptions.
7. **`GetTagsBySerials`**: Returns batch status (1=Active, 2=Freezed, 3=Used, 4=Revoked, 5=Exited), EPC codes, current warehouse code, and specific warehouse location.
8. **`DocumentForGeneral`**: Receives general warehouse transaction documents (Purchase Receipts [Type 1], Transfer Receipts [Type 36], Center Consumption [Type 4], and Return-to-Warehouse).
9. **`GetRequestResponse`**: Queries the stored execution result of a previous request using its `commandUniqueId`.
10. **`SetPrintFormat`**: Assigns specific print layout template codes (`printFormatCode`) to target batches for label generation.

---

## 3. Real-Time Event Push Messages (Silo to TeamYar)

Silo transmits 4 event-driven push messages to TeamYar endpoint `POST /public/bot/run/` with Bearer token authentication:

1. **`TagRegistered`**: Triggered when an RFID tag is physically attached and registered. Sends EPC, batch serial, quantity, and warehouse metadata to enable TeamYar to finalize draft receiving vouchers.
2. **`Locate`**: Triggered when physical movement is scanned at gates or via handheld devices. Contains `operationCode`, source/destination warehouse codes (e.g., Staging Dock 207, Scrap Warehouse 211), and serial arrays.
3. **`QcResult`**: Triggered upon completion of Quality Control inspection via handheld devices. Contains `result` (1=Pass, 2=Fail/Freeze) and inspection responses. Failed batches (result=2) are frozen in Silo to prevent authorization for movement or dispatch.
4. **`ExitConfirmed`**: Triggered when all items belonging to a Sales Authorization clear the exit gate. Contains `salesDocumentCode`, `gateCode`, vehicle plate number, waybill number, and driver name.

---

## 4. Interactive Production Consumption Protocol

To manage tag-scanned material consumption on the production floor:

1. **`ConsumptionRequest` (Silo → TeamYar):** Initiated when an operator scans an RFID tag. Silo transmits `commandUniqueId`, `eventTime`, `serials`, `location`, `requestedBy`, `consumptionUnit`, and `requestingUnit`.
2. **Draft Creation:** TeamYar generates a draft consumption voucher for warehouse keeper review.
3. **`ConsumptionDecision` (TeamYar → Silo):** TeamYar posts back the decision (`status`: `approved` or `rejected`), `documentCode`, `date`, approved `serials`, and `reason`.
4. **`ConsumptionCancel` (Silo → TeamYar):** If an operator mistakenly scans an item in Silo, Silo sends `ConsumptionCancel` with the original `commandUniqueId` to void the pending request before TeamYar approval.

---

## 5. End-to-End Operational Scenarios

### Scenario A: Raw Material Receiving & Quality Control
1. Draft receiving voucher created in TeamYar → generates batch number.
2. TeamYar calls `SaveTag` to transmit batch details and printing parameters to Silo.
3. Operator attaches RFID tag → Silo pushes `TagRegistered` (EPC and batch serial) to TeamYar.
4. Quality Control inspection conducted on handheld → Silo pushes `QcResult`.
   - If Pass (`result=1`): Batch becomes available for transfer/consumption.
   - If Fail (`result=2`): Batch is frozen in Silo and movement is blocked.
5. TeamYar finalizes inventory receipt upon receiving `TagRegistered` and a passing `QcResult`.

### Scenario B: Inter-Warehouse & Scrap Transfers
1. Physical movement scanned by gate/handheld.
2. Silo pushes `Locate` message to TeamYar with `operationCode`, source warehouse, and destination warehouse (Destination 211 for scrap).
3. TeamYar creates a draft transfer voucher for warehouse keeper review.
4. Upon approval, TeamYar calls `VerifyLocate` with `operationCode` to finalize batch status in Silo.

### Scenario C: Production Material Consumption
- **Tag Scan (Silo-Initiated):** Scan tag → Silo sends `ConsumptionRequest` → TeamYar creates draft → Keeper approves/rejects → TeamYar calls `ConsumptionDecision` (or Silo cancels via `ConsumptionCancel`).
- **Manual Slip (TeamYar-Initiated):** Voucher entered in TeamYar → TeamYar calls `SerialConsumption` in Silo to mark batches as "Used".

### Scenario D: Sales Dispatch & Exit Gate Clearance
1. Sales Authorization created in TeamYar → Sent to Silo via `DocumentForSales`.
2. Goods moved to Staging Dock (Warehouse 207) → Silo sends `Locate` with `destinationWarehouseCode = 207` and `salesDocumentCode`.
3. Vehicle passes Exit Gate → System validates 100% item match against Sales Authorization.
4. Silo pushes `ExitConfirmed` with vehicle plate, waybill, and driver details.
5. TeamYar finalizes delivery invoice and issues official exit permit.

### Scenario E: Document Edits, Reversals, & Revocations
- **Pre-Movement Edit:** Order edited before physical scan → Re-sent via `DocumentForSales` (`opType = 2`).
- **Post-Movement Edit:** Return-to-Warehouse document created in TeamYar and sent via `DocumentForGeneral` to reverse physical relocation before issuing new documents.
- **QC Quantity Adjustment / Code Change:** Quantity changes use `UpdateTagCount`. Product code changes require revoking old batch via `RevokeTags` and creating a new batch via `SaveTag`.
