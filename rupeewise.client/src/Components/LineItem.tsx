import { useContext, useState } from "react";
import {
  entityTypeMap,
  type entityEnum,
  type GenericRecordBaseType,
} from "../utils/models";
import { Box, Grid, Stack, Collapse, Typography } from "@mui/material"; // Added Collapse
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faAngleDown,
  faBan,
  faPenToSquare,
} from "@fortawesome/free-solid-svg-icons";
import AddUpdateGenericRecord from "./AddGenericRecord";
import { EntityContext } from "./ViewGenericRecords";
import DialogBox from "./Dialog";

export type LineItemProps = {
  label: string;
  value: GenericRecordBaseType;
  updateUrl: string;
  onDelete: () => void;
};

export const ExpandIcon = () => {
  const [expanded, setExpanded] = useState(false);
  return (
    <Box
      sx={{
        "&:hover": {
          color: "blue",
          backgroundColor: "transparent",
        },
      }}
      onClick={() => {
        setExpanded((current) => !current);
      }}
    >
      <FontAwesomeIcon
        icon={faAngleDown}
        style={{
          transform: expanded ? "rotate(0deg)" : "rotate(90deg)",
          transition: "transform 0.3s ease-in-out",
        }}
      />
    </Box>
  );
};

const LineItem = (props: Readonly<LineItemProps>) => {
  const [expanded, setExpanded] = useState<
    "Details" | "Update" | "Delete" | null
  >(null);
  const entity =
    useContext<(typeof entityEnum)[keyof typeof entityEnum]>(EntityContext);

  const Details = () => {
    return (
      <Grid
        container
        spacing={2}
        sx={{
          padding: "10px",
          marginBottom: "10px",
          width: "100%",
        }}
      >
        {Object.entries(props.value).map(([key, value]) => (
          <Grid size={4} key={key}>
            <Stack direction="row" spacing={1}>
              <Box>
                <strong>{key}:</strong> {value as string}
              </Box>
            </Stack>
          </Grid>
        ))}
      </Grid>
    );
  };

  const Update = () => {
    // todo: cache busting
    return (
      <AddUpdateGenericRecord
        heading={`Update ${entity}`}
        data={props.value}
        fieldMap={entityTypeMap[entity]}
        mode="update"
        url={props.updateUrl}
      />
    );
  };

  return (
    <Box sx={{ width: "1200px" }}>
      <Grid
        container
        spacing={2}
        sx={{
          backgroundColor: "white",
          padding: "15px",
          marginBottom: "10px",
          width: "100%",
          cursor: "pointer",
        }}
        onClick={() => setExpanded((e) => (!e ? "Details" : null))}
      >
        <Grid
          size={10}
          sx={{ display: "flex", justifyContent: "left", alignItems: "center" }}
        >
          <Typography variant="body1" sx={{ fontWeight: "bold" }}>
            {props.label}
          </Typography>
        </Grid>
        <Grid
          size={2}
          sx={{
            display: "flex",
            justifyContent: "right",
            alignItems: "center",
          }}
        >
          <Stack direction="row" spacing={2}>
            <Box
              sx={{
                "&:hover": {
                  color: "blue",
                  backgroundColor: "transparent",
                },
              }}
              onClick={(e) => {
                setExpanded((e) => (e !== "Update" ? "Update" : null));
                e.stopPropagation();
              }}
            >
              <FontAwesomeIcon icon={faPenToSquare} />
            </Box>
            <Box
              sx={{
                "&:hover": {
                  color: "red",
                  backgroundColor: "transparent",
                },
              }}
              onClick={(e) => {
                setExpanded("Delete");
                e.stopPropagation();
              }}
            >
              <FontAwesomeIcon icon={faBan} />
            </Box>
            <ExpandIcon />
          </Stack>
        </Grid>

        <Grid
          size={12}
          sx={{ padding: expanded ? undefined : 0, transition: "padding 0.3s" }}
          onClick={(e) => e.stopPropagation()}
        >
          <Collapse in={expanded !== null} timeout="auto" unmountOnExit>
            {expanded === "Details" && <Details />}
            {expanded === "Update" && <Update />}
          </Collapse>
        </Grid>
      </Grid>
      {expanded === "Delete" && (
        <DialogBox
          heading="Delete Record"
          content="Are you sure you want to delete this record?"
          confirmText="Delete"
          open={true}
          onClose={() => setExpanded(null)}
          onConfirm={() => props.onDelete()}
        />
      )}
    </Box>
  );
};

export default LineItem;
