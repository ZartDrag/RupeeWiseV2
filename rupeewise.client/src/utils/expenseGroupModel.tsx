import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const EXPENSE_GROUP_KEYS = [
  { key: "Name", label: "Expense Group Name", type: "string", isRequired: true },
  { key: "Limit", label: "Limit", type: "string", isRequired: true },
  { key: "Category", label: "Category", type: "string", isRequired: true }
] as const satisfies keyType[];

export type ExpenseGroupInfo = GenericRecordBaseType & {
    [F in typeof EXPENSE_GROUP_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultExpenseGroupInfo: ExpenseGroupInfo = {
    Name: "",
    Limit: "",
    Category: "",
}