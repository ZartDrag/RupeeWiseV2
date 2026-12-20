import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Box,
  Card,
  CardContent,
  Typography,
} from "@mui/material";
import { useState } from "react";
import type { ExpenseData } from "./ViewExpenses";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faAngleDown } from "@fortawesome/free-solid-svg-icons";

function Expense(prop: ExpenseData & { onDelete: (expenseId: number, updateAmount: boolean) => void }) {
  const [confirming, setConfirming] = useState(false);
  const [reverseBalance, setReverseBalance] = useState(true);
  const paymentRendering = (paymentMethod: string, payment: any) => {
    switch (paymentMethod) {
      case "Card":
        return (
          <Box
            sx={{
              display: "flex",
              flexDirection: "column",
              textAlign: "start",
            }}
          >
            <Typography align="center" sx={{ mb: 0.5 }}>
              Card
            </Typography>
            <Typography component="span">
              Card Number: {payment.cardNumber}
            </Typography>
            <Typography component="span">Card Name: {payment.name}</Typography>
            <Typography component="span">
              Card Limit: {payment.limit}
            </Typography>
            <Typography component="span">
              Billing Cycle: {payment.billingCycle}
            </Typography>
            <Typography component="span">
              Avaialble Limit: {payment.availableLimit}
            </Typography>
          </Box>
        );
      case "Bank":
        return (
          <Box sx={{ display: "flex", flexDirection: "column" }}>
            <Typography sx={{ mb: 0.5 }}>Bank</Typography>
            <Typography component="span">
              Bank Account Number: {payment.accountNumber}
            </Typography>
            <Typography component="span">
              Bank Name: {payment.bankName}
            </Typography>
            <Typography component="span">Balance: {payment.balance}</Typography>
          </Box>
        );
      case "Cash":
        return (
          <Box sx={{ display: "flex", flexDirection: "column" }}>
            <Typography sx={{ mb: 0.5 }}>Cash</Typography>
            <Typography component="span">
              Available Balance: {payment.amount}
            </Typography>
          </Box>
        );
      default:
        return null;
    }
  };

  return (
    <Box
      className="col-lg"
      sx={{ display: "flex", justifyContent: "center", my: 4 }}
    >
      <Card
        sx={{
          width: "22rem",
          border: "1px solid rgba(0, 0, 0, .175)",
          borderRadius: "0.375rem",
          boxShadow: "none",
        }}
      >
        <CardContent sx={{ p: 3, "&:last-child": { pb: 3 } }}>
          <Box
            sx={{
              display: "flex",
              justifyContent: "space-between",
              alignItems: "center",
              mb: 1,
            }}
          >
            <Typography variant="h5" component="span" sx={{ fontWeight: 600 }}>
              {prop.name}
            </Typography>
            <Typography variant="h5" component="span">
              ₹{prop.amount}
            </Typography>
          </Box>

          <Typography
            color="text.secondary"
            sx={{ mb: 1.5, textAlign: "center" }}
          >
            {prop.date}
          </Typography>

          <Typography component="p" sx={{ mb: 1.5, textAlign: "center" }}>
            Expense Action:{" "}
            <Typography
              component="span"
              color="success.main"
              sx={{ display: "inline" }}
            >
              {prop.expenseAction}
            </Typography>
          </Typography>

          <Box
            sx={{
              border: "1px solid rgba(0, 0, 0, 0.12)",
              borderRadius: 2,
              overflow: "hidden",
            }}
          >
            <Accordion
              disableGutters
              sx={{
                borderBottom: "1px solid rgba(0, 0, 0, 0.12)",
                boxShadow: "none",
                "&:before": { display: "none" },
              }}
            >
              <AccordionSummary
                expandIcon={<FontAwesomeIcon icon={faAngleDown} />}
                sx={{
                  px: 2,
                  minHeight: 0,
                  "& .MuiAccordionSummary-content": { my: 1.5 },
                }}
              >
                <Typography>Payment Mode</Typography>
              </AccordionSummary>
              <AccordionDetails sx={{ px: 2, pt: 0.5 }}>
                {paymentRendering(prop.paymentMethod, prop.payment)}
              </AccordionDetails>
            </Accordion>

            <Accordion
              disableGutters
              sx={{ boxShadow: "none", "&:before": { display: "none" } }}
            >
              <AccordionSummary
                expandIcon={<FontAwesomeIcon icon={faAngleDown} />}
                sx={{
                  px: 2,
                  minHeight: 0,
                  "& .MuiAccordionSummary-content": { my: 1.5 },
                }}
              >
                <Typography>Expense Category</Typography>
              </AccordionSummary>
              <AccordionDetails sx={{ px: 2, pt: 0.5 }}>
                <Typography component="p" sx={{ mb: 0.5 }}>
                  {prop.expenseGroup.name}
                </Typography>
                <Box sx={{ display: "flex", flexDirection: "column" }}>
                  <Typography color="text.secondary">
                    {prop.expenseGroup.category}
                  </Typography>
                  <Typography component="span">
                    Limit: ₹{prop.expenseGroup.limit}
                  </Typography>
                </Box>
              </AccordionDetails>
            </Accordion>
          </Box>
          {confirming ? (
            <Box sx={{ mt: 2, textAlign: "left" }}>
              <label>
                <input
                  type="checkbox"
                  checked={reverseBalance}
                  onChange={(event) => setReverseBalance(event.target.checked)}
                />{" "}
                Reverse the balance
              </label>
              <Box sx={{ display: "flex", gap: 1, mt: 1 }}>
                <button
                  type="button"
                  className="btn btn-danger btn-sm"
                  onClick={() => prop.onDelete(prop.id, reverseBalance)}
                >
                  Delete
                </button>
                <button type="button" className="btn btn-outline-secondary btn-sm" onClick={() => setConfirming(false)}>
                  Cancel
                </button>
              </Box>
            </Box>
          ) : (
            <button type="button" className="btn btn-outline-danger btn-sm mt-3" onClick={() => setConfirming(true)}>
              Delete
            </button>
          )}
        </CardContent>
      </Card>
    </Box>
  );
}

export default Expense;
