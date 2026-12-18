import { Box, Typography } from "@mui/material";
import axios from "axios";
import { useState, useEffect, createContext } from "react";
import LineItem from "./LineItem";
import type { GenericRecordBaseType } from "../utils/models";
import { callToast } from "./Toaster";

export type ViewGenericRecordsProps = {
  entity: string;
  url: string;
  editUrl: string;
  deleteUrl: string;
  keyKey: string;
  valueKey: string;
};

export const EntityContext = createContext<string>("");

const ViewGenericRecords = (props: Readonly<ViewGenericRecordsProps>) => {
  const [data, setData] = useState<GenericRecordBaseType[]>([]);
  const [loading, setLoading] = useState(true);

  const getDeleteHandler = (value: string) => {
    const url = `${props.deleteUrl}?${props.keyKey}=${value}`;

    const call = () => {
      axios
        .delete(url)
        .then(() => {
          callToast("success", "Record deleted successfully");
        })
        .catch((error) => {
          callToast("error", "Error deleting record: " + error.message);
        });
    };

    return call;
  };

  const fetchData = async () => {
    try {
      setLoading(true);
      const response = await axios.get(props.url);
      setData(response.data);
    } catch (error) {
      console.error("Error fetching data:", error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  return (
    <EntityContext.Provider value={props.entity}>
      <Box>
        <Typography variant="h4" gutterBottom>
          {props.entity} Information
        </Typography>
        {loading ? (
          <p>Loading...</p>
        ) : (
          data.map((item) => (
            <LineItem
              key={(item as any)[props.keyKey]}
              label={(item as any)[props.valueKey]}
              value={item}
              updateUrl={props.editUrl}
              onDelete={() => {
                getDeleteHandler((item as any)[props.keyKey])();
                fetchData();
              }}
            />
          ))
        )}
      </Box>
    </EntityContext.Provider>
  );
};

export default ViewGenericRecords;
