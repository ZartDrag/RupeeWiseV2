import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const CARD_INFO_KEYS = [
  { key: "cardNumber", label: "Card Number", type: "string", isRequired: true, isDisabled: true },
  { key: "name", label: "Name", type: "string", isRequired: true, isDisabled: false },
  { key: "limit", label: "Credit Limit", type: "number", isRequired: true, isDisabled: false },
  { key: "billingCycle", label: "Billing Cycle", type: "string", isRequired: true, isDisabled: false },
  { key: "availableLimit", label: "Available Limit", type: "numberOrNull", isRequired: false, isDisabled: false }
] as const satisfies keyType[];

export type CardInfo = GenericRecordBaseType & {
    [F in typeof CARD_INFO_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultCardInfo: CardInfo = {
    cardNumber: "",
    name: "",
    limit: 0,
    billingCycle: "",
    availableLimit: null
}