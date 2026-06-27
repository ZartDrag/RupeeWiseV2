import type { GenericRecordBaseType, keyType, TypeMap } from "./models";

export const CARD_INFO_KEYS = [
  { key: "CardNumber", label: "Card Number", type: "string", isRequired: true },
  { key: "Name", label: "Name", type: "string", isRequired: true },
  { key: "Limit", label: "Credit Limit", type: "number", isRequired: true },
  { key: "BillingCycle", label: "Billing Cycle", type: "string", isRequired: true },
  { key: "AvailableLimit", label: "Available Limit", type: "numberOrNull", isRequired: false }
] as const satisfies keyType[];

export type CardInfo = GenericRecordBaseType & {
    [F in typeof CARD_INFO_KEYS[number] as F['key']]: TypeMap[F['type']];
}

export const DefaultCardInfo: CardInfo = {
    CardNumber: "",
    Name: "",
    Limit: 0,
    BillingCycle: "",
    AvailableLimit: null
}