import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogTitle from "@mui/material/DialogTitle";

type DialogProps = {
  heading: string;
  content: string;
  confirmText?: string;
  open: boolean;
  onClose: () => void;
  onConfirm?: () => void;
};

export default function DialogBox(props: DialogProps) {
  return (
    <Dialog
      open={props.open}
      onClose={props.onClose}
      aria-labelledby="alert-dialog-title"
      aria-describedby="alert-dialog-description"
      role="alertdialog"
    >
      <DialogTitle id="alert-dialog-title">{props.heading}</DialogTitle>
      <DialogContent>
        <DialogContentText id="alert-dialog-description">
          {props.content}
        </DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        {props.onConfirm && (
          <Button
            onClick={() => {
              props.onConfirm!();
              props.onClose();
            }}
            autoFocus
          >
            {props.confirmText || "Confirm"}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  );
}
