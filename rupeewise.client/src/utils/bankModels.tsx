import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const BANK_INFO_KEYS = [
  { key: "accountNumber", label: "Account Number", type: "string", isRequired: true, isDisabled: true },
  { key: "bankName", label: "Bank Name", type: "string", isRequired: true, isDisabled: false },
  { key: "balance", label: "Balance", type: "numberOrNull", isRequired: true, isDisabled: false }
] as const satisfies keyType[];

export type BankInfo = GenericRecordBaseType & {
    [F in typeof BANK_INFO_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultBankInfo: BankInfo = {
    accountNumber: "",
    bankName: "",
    balance: 0,
}