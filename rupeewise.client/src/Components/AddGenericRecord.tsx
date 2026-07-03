import { useForm } from "react-hook-form";
import axios from "axios";
import { callToast } from "./Toaster";
import Typography from "@mui/material/Typography";
import Box from "@mui/material/Box";
import TextField from "@mui/material/TextField";
import Button from "@mui/material/Button";
import Checkbox from "@mui/material/Checkbox";
import FormControlLabel from "@mui/material/FormControlLabel";
import type { GenericRecordBaseType, keyType } from "../utils/models";

export type GenericRecordParams = {
  heading: string;
  data: GenericRecordBaseType;
  fieldMap: keyType[];
  url: string;
  mode: "add" | "update";
};

const AddUpdateGenericRecord = (props: Readonly<GenericRecordParams>) => {
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { isSubmitting, errors },
  } = useForm<GenericRecordBaseType>({
    defaultValues: props.data,
  });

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
  };

  const onSubmit = async (data: GenericRecordBaseType) => {
    try {
      await axios.post(props.url, data);
      reset();
      callToast("success", "Details added successfully");
    } catch (error) {
      errorToast(error);
    }
  };

  errors.root && callToast("error", errors.root.message as string);

  return (
    <Box
      sx={{ mt: 4, px: 2, backgroundColor: "white", borderRadius: 1, py: 2 }}
    >
      <Typography variant="h6" sx={{ fontWeight: "bold", mb: 2 }}>
        {props.heading}
      </Typography>

      <Box component="form" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Box
          sx={{
            display: "grid",
            gap: 3,
            gridTemplateColumns: "repeat(1, minmax(0, 1fr))",
            "@media (min-width: 900px)": {
              gridTemplateColumns: "repeat(2, minmax(0, 1fr))",
            },
            "@media (min-width: 1200px)": {
              gridTemplateColumns: "repeat(3, minmax(0, 1fr))",
            },
          }}
        >
          {props.fieldMap.map((field) => (
            <Box key={field.key}>
              {field.type === "boolean" ? (
                <FormControlLabel
                  control={
                    <Checkbox
                      {...register(field.key as keyof GenericRecordBaseType, {
                        required: field.isRequired,
                      })}
                      disabled={
                        isSubmitting ||
                        (props.mode === "update" && field.isDisabled)
                      }
                    />
                  }
                  label={field.label}
                />
              ) : (
                <TextField
                  fullWidth
                  id={field.key}
                  label={field.label}
                  type={field.type === "string" ? "text" : field.type}
                  required={field.isRequired}
                  disabled={
                    isSubmitting ||
                    (props.mode === "update" && field.isDisabled)
                  }
                  {...register(field.key as keyof GenericRecordBaseType, {
                    required: field.isRequired,
                  })}
                />
              )}
            </Box>
          ))}
        </Box>

        <Box sx={{ mt: 4 }}>
          <Button
            variant="contained"
            color="primary"
            type="submit"
            size="large"
            disabled={isSubmitting}
          >
            Submit
          </Button>
        </Box>
      </Box>
    </Box>
  );
};

export default AddUpdateGenericRecord;
