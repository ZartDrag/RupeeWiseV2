import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const EXPENSE_GROUP_KEYS = [
  { key: "name", label: "Expense Group Name", type: "string", isRequired: true, isDisabled: true },
  { key: "limit", label: "Limit", type: "string", isRequired: true, isDisabled: false },
  { key: "category", label: "Category", type: "string", isRequired: true, isDisabled: false }
] as const satisfies keyType[];

export type ExpenseGroupInfo = GenericRecordBaseType & {
    [F in typeof EXPENSE_GROUP_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultExpenseGroupInfo: ExpenseGroupInfo = {
    name: "",
    limit: "",
    category: "",
}