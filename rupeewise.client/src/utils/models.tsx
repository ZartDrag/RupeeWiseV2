import { BANK_INFO_KEYS } from "./bankModels"
import { CARD_INFO_KEYS } from "./cardModels";
import { EXPENSE_GROUP_KEYS } from "./expenseGroupModel";



export type GenericRecordBaseType = { }

export type TypeMap = {
  string: string;
  number: number;
  boolean: boolean;
  numberOrNull: number | null;
}

export type keyType = {
  key: string,
  label: string,
  type: keyof TypeMap
  isRequired: boolean
  isDisabled: boolean
}

export const entityEnum = {
  Card: "Card",
  Bank: "Bank",
  ExpenseGroup: "ExpenseGroup"
}

export const entityTypeMap: Record<(typeof entityEnum)[keyof typeof entityEnum], keyType[]> = {
  Card: CARD_INFO_KEYS,
  Bank: BANK_INFO_KEYS,
  ExpenseGroup: EXPENSE_GROUP_KEYS
}
