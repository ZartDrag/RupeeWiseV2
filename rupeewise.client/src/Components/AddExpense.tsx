import Button from 'react-bootstrap/Button';
import Col from 'react-bootstrap/Col';
import Form from 'react-bootstrap/Form';
import Row from 'react-bootstrap/Row';
import { useEffect, useState } from "react";
import axios from "axios";
import { useForm } from "react-hook-form"
import ToastSuccess from './ToastSuccess';
import ToastError from './ToastError';

export default function AddExpense() {

  type ExpenseFormData = {
    name: string;
    amount: number;
    date: string;
    expenseAction: number;
    paymentMethod: number;
    paymentId: number;
    expenseGroupId: number;
  };

  const {
    register,
    handleSubmit,
    watch,
    reset,
    setError,
    formState: { isSubmitting, errors },
  } = useForm<ExpenseFormData>()

  const [PaymentTypes, SetPaymentTypes] = useState<Record<string, number>>({});

  const [ExpenseCategories, SetExpenseCategories] = useState<Record<number, string>>({});

  const [PaymentOptions, SetPaymentOptions] = useState<Record<number, string>>({});

  const [Success, SetSuccess] = useState(false);

  const paymentMethod = watch("paymentMethod");

  useEffect(() => {
    const fetchPaymentTypes = async () => {
      try {
        const res = await axios.get("/api/Expense/GetPaymentMethods");
        SetPaymentTypes(res.data);
      } catch (error) {
        console.error(error);
      }
    };

    fetchPaymentTypes();
  }, []);

  useEffect(() => {
    const fetchExpenseCategories = async () => {
      try {
        const res = await axios.get("/api/ExpenseGroup/GetExpenseCategories");
        SetExpenseCategories(res.data);
      } catch (error) {
        console.error(error);
      }
    };

    fetchExpenseCategories();
  }, []);

  useEffect(() => {
    const fetchPaymentOptions = async () => {
      if (!paymentMethod) {
        SetPaymentOptions({});
        return;
      }
      try {
        const res = await axios.get("/api/Expense/GetPaymentSources", {
          params: {
            paymentMethod,
          },
        });
        SetPaymentOptions(res.data);
      } catch (error) {
        console.error(error);
      }
    };

    fetchPaymentOptions();
  }, [paymentMethod]);

  const onSubmit = async (data: ExpenseFormData) => {
    console.log(data);
    SetSuccess(false);
    try {
      const res = await axios.post("/api/Expense/AddExpenseInfo", data);
      console.log(res.status);
      reset();
      SetSuccess(true);
    } catch (error) {
      console.error(error);
      if (axios.isAxiosError(error)) {
        setError("root", {
          type: "server",
          message: error.response?.data?.message || "Something went wrong",
        });
      } else {
        setError("root", {
          type: "unknown",
          message: "Unexpected error",
        });
      }
    }
  };


  return (
    <div className="container">
      <div className="row">
        <div
          className="col-md-6 position-absolute start-0"
          style={{ top: "150px" }}
        >
          This section will be updated soooooooooon
        </div>
        <div
          className="col-md-6 position-absolute start-50"
          style={{ top: "100px" }}
        >
          <Form
            style={{ width: "70%", marginLeft: "150px" }}
            className="text-start"
            onSubmit={handleSubmit(onSubmit)}
          >

            {Success && <><ToastSuccess /><br /></>}
            {errors.root && <><ToastError errormessage={errors.root.message as string} /><br /></>}


            <Row className="mb-3">
              <Form.Group as={Col} controlId="expenseName">
                <Form.Label>Name</Form.Label>
                <Form.Control type="text" required maxLength={20} placeholder="Expense Name" {...register("name")} />
              </Form.Group>

              <Form.Group as={Col} controlId="expenseAmount">
                <Form.Label>Amount</Form.Label>
                <Form.Control type="number" min="1" required placeholder="Amount" {...register("amount")} />
              </Form.Group>
            </Row>

            <Form.Group className="mb-3" controlId="expenseDate">
              <Form.Label>Date</Form.Label>
              <Form.Control required type="date" {...register("date")} />
            </Form.Group>

            <Row className="mb-3">
              <Form.Group as={Col} controlId="expenseAction">
                <Form.Label>Action</Form.Label>
                <Form.Select defaultValue="" required {...register("expenseAction", { valueAsNumber: true })}>
                  <option value="" disabled>Choose...</option>
                  <option value="1">Credit</option>
                  <option value="2">Debit</option>
                </Form.Select>
              </Form.Group>

              <Form.Group as={Col} controlId="expenseType">
                <Form.Label>Payment Type</Form.Label>
                <Form.Select defaultValue="" required {...register("paymentMethod", { valueAsNumber: true })}>
                  <option value="" disabled>Choose...</option>
                  {Object.entries(PaymentTypes).map(([value, key]) => (
                    <option key={key} value={key}>{value}</option>
                  ))}
                </Form.Select>
              </Form.Group>
            </Row>

            {Number(paymentMethod) > 0 && (<Form.Group className="mb-3" controlId="PaymentOption">
              <Form.Label>Payment Option</Form.Label>
              <Form.Select defaultValue="" required {...register("paymentId")}>
                <option value="" disabled>Choose...</option>
                {Object.entries(PaymentOptions).map(([key, value]) => (
                  <option key={key} value={key}>{value}</option>
                ))}
              </Form.Select>
            </Form.Group>)}

            <Form.Group className="mb-3" controlId="expenseCategory">
              <Form.Label>Category</Form.Label>
              <Form.Select defaultValue="" required {...register("expenseGroupId")}>
                <option value="" disabled>Choose...</option>
                {Object.entries(ExpenseCategories).map(([key, value]) => (
                  <option key={key} value={key}>{value}</option>
                ))}
              </Form.Select>
            </Form.Group>

            <Button className="mt-3" variant="primary" type="submit" disabled={isSubmitting}>
              Submit
            </Button>
          </Form>
        </div>
      </div>
    </div>
  );
}
