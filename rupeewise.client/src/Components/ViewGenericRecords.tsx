import { Box, Typography } from "@mui/material";
import axios from "axios";
import { useState, useEffect } from "react";
import LineItem from "./LineItem";
import type { GenericRecordBaseType } from "../utils/models";

export type ViewGenericRecordsProps = {
  heading: string;
  url: string;
  editUrl: string;
  keyKey: string;
  valueKey: string;
};

const ViewGenericRecords = (props: Readonly<ViewGenericRecordsProps>) => {
  const [data, setData] = useState<GenericRecordBaseType[]>([]);
  const [loading, setLoading] = useState(true);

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
    <Box>
      <Typography variant="h4" gutterBottom>
        {props.heading}
      </Typography>
      {loading ? (
        <p>Loading...</p>
      ) : (
        data.map(
          (
            item,
          ) => (
            <LineItem
              key={(item as any)[props.keyKey]}
              label={(item as any)[props.valueKey]}
              value={item}
              redirectRoute={props.editUrl}
            />
          ),
        )
      )}
    </Box>
  );
};

export default ViewGenericRecords;
