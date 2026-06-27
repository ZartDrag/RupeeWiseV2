import { Button, Col, Row } from 'react-bootstrap'
import type { GenericRecordBaseType, GenericRecordParams } from '../utils/models'
import Form from 'react-bootstrap/Form'
import { useForm } from 'react-hook-form'
import axios from 'axios'
import { callToast } from './Toaster'
import { DefaultCardInfo } from '../utils/cardModels'

const AddGenericRecord = (props: GenericRecordParams) => {
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { isSubmitting, errors },
  } = useForm<GenericRecordBaseType> ({
    defaultValues: props.data ?? DefaultCardInfo
  })

  const errorToast = (error: unknown) => {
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

  const onSubmit = async (data: GenericRecordBaseType) => {
    try {
      console.log(JSON.stringify(data));
      await axios.post(props.url, data);
      reset();
      callToast("success", "Details added successfully");
    } catch (error) {
      errorToast(error);
    }
  }

  errors.root && callToast("error", errors.root.message as string);

  return (
    <div className="container mt-4">
      <h1 className="mb-4">{props.heading}</h1>
      <Form onSubmit={handleSubmit(onSubmit)}>
        {/* Use a Row with gutter spacing */}
        <Row className="g-4">
          {props.fieldMap.map((field) => (
            /* 
               Responsive Column logic:
               xs={12} - 1 column on mobile
               md={6}  - 2 columns on tablets
               lg={4}  - 3 columns on desktops
            */
            <Col xs={12} md={6} lg={4} key={field.key}>
              <Form.Group controlId={field.key}>
                <Form.Label className="fw-bold">
                  {field.label}
                </Form.Label>
                {field.type === 'boolean' ? (
                  <Form.Check
                    type="checkbox"
                    label={field.label}
                    className="mt-1"
                    required={field.isRequired}
                    {...register(field.key as keyof GenericRecordBaseType, { required: field.isRequired })}
                  />
                ) : (
                  <Form.Control
                    type={field.type === 'string' ? 'text' : field.type}
                    placeholder={field.label}
                    required={field.isRequired}
                    {...register(field.key as keyof GenericRecordBaseType, { required: field.isRequired })}
                  />
                )}
              </Form.Group>
            </Col>
          ))}
        </Row>

        <Row className="mt-4">
          <Col>
            <Button variant="primary" type="submit" size="lg" disabled={isSubmitting}>
              Submit
            </Button>
          </Col>
        </Row>
      </Form>
    </div>
  )
}

export default AddGenericRecord