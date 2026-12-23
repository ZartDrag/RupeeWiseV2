export type ProductCard = {
  code: string;
  title: string;
  path: string;
  summary: string;
};

export const products: ProductCard[] = [
  {
    code: "rupeewise",
    title: "RupeeWise",
    path: "/rupeewise",
    summary:
      "Personal expenses, credit cards, bank accounts, and budgets in one ledger.",
  },
];
