export type GenericRecordParams = {
  heading: string,
  data?: GenericRecordBaseType,
  fieldMap : keyType[]
  url: string
}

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
}