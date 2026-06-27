import { useState } from "react";
import type { GenericRecordBaseType } from "../utils/models";
import { Box, Grid, Stack } from "@mui/material";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faAngleDown,
  faAngleLeft,
  faBan,
  faPenToSquare,
} from "@fortawesome/free-solid-svg-icons";

export type LineItemProps = {
  label: string;
  value: GenericRecordBaseType;
  redirectRoute: string;
};

const LineItem = (props: Readonly<LineItemProps>) => {
  const [expanded, setExpanded] = useState(false);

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
        onClick={() => setExpanded(!expanded)}
      >
        <Grid
          size={10}
          sx={{ display: "flex", justifyContent: "left", alignItems: "center" }}
        >
          {props.label}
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
            >
              <FontAwesomeIcon icon={faBan} />
            </Box>
            <Box
              sx={{
                "&:hover": {
                  color: "blue",
                  backgroundColor: "transparent",
                },
              }}
            >
              <FontAwesomeIcon icon={expanded ? faAngleDown : faAngleLeft} />
            </Box>
          </Stack>
        </Grid>
        {expanded && (
          <>
            <Grid size={12}>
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
            </Grid>
          </>
        )}
      </Grid>
    </Box>
  );
};

export default LineItem;
