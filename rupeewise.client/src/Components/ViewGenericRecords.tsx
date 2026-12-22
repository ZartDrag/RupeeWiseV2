import { Box, Typography } from "@mui/material";
import { useState, useEffect, createContext } from "react";
import { Link } from "react-router-dom";
import LineItem from "./LineItem";
import type { GenericRecordBaseType } from "../utils/models";
import { callToast } from "./Toaster";
import { errorMessage, http } from "../api/http";

export type ViewGenericRecordsProps = {
  entity: string;
  url: string;
  editUrl: string;
  deleteUrl: string;
  keyKey: string;
  valueKey: string;
  deleteQueryKey?: string;
  addPath?: string;
  refreshKey?: number;
};

export const EntityContext = createContext<string>("");

const ViewGenericRecords = (props: Readonly<ViewGenericRecordsProps>) => {
  const [data, setData] = useState<GenericRecordBaseType[]>([]);
  const [loading, setLoading] = useState(true);

  const deleteRecord = async (value: string) => {
    const queryKey = props.deleteQueryKey ?? props.keyKey;
    try {
      await http.delete(props.deleteUrl, { params: { [queryKey]: value } });
      callToast("success", "Record deleted successfully");
      await fetchData();
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  const fetchData = async () => {
    try {
      setLoading(true);
      const response = await http.get<GenericRecordBaseType[]>(props.url);
      setData(response.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void fetchData();
  }, [props.url, props.refreshKey]);

  return (
    <EntityContext.Provider value={props.entity}>
      <Box>
        <Typography variant="h4" gutterBottom>
          {props.entity} Information
        </Typography>
        {loading ? (
          <p>Loading...</p>
        ) : data.length === 0 ? (
          <p>
            No {props.entity} records yet.
            {props.addPath ? <> <Link to={props.addPath}>Add one</Link>.</> : null}
          </p>
        ) : (
          data.map((item) => (
            <LineItem
              key={(item as any)[props.keyKey]}
              label={(item as any)[props.valueKey]}
              value={item}
              updateUrl={props.editUrl}
              onDelete={() => {
                void deleteRecord(String((item as any)[props.keyKey]));
              }}
            />
          ))
        )}
      </Box>
    </EntityContext.Provider>
  );
};

export default ViewGenericRecords;
