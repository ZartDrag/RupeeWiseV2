import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const BANK_INFO_KEYS = [
  { key: "AccountNumber", label: "Account Number", type: "string", isRequired: true },
  { key: "BankName", label: "Bank Name", type: "string", isRequired: true },
  { key: "Balance", label: "Balance", type: "numberOrNull", isRequired: true }
] as const satisfies keyType[];

export type BankInfo = GenericRecordBaseType & {
    [F in typeof BANK_INFO_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultBankInfo: BankInfo = {
    AccountNumber: "",
    BankName: "",
    Balance: 0,
}