import { match } from "ts-pattern";

export type TableState = {
  editingId: string | null;
  editValue: string;
  deleteConfirmId: string | null;
  deleteConfirmName: string;
  deletingId: string | null;
};

export type TableAction =
  | { type: "START_EDIT"; id: string; name: string }
  | { type: "SET_EDIT_VALUE"; value: string }
  | { type: "CANCEL_EDIT" }
  | { type: "FINISH_EDIT" }
  | { type: "REQUEST_DELETE"; id: string; name: string }
  | { type: "START_DELETING" }
  | { type: "FINISH_DELETE" };

export const initialTableState: TableState = {
  editingId: null,
  editValue: "",
  deleteConfirmId: null,
  deleteConfirmName: "",
  deletingId: null,
};

export function tableReducer(
  state: TableState,
  action: TableAction,
): TableState {
  return match(action)
    .with({ type: "START_EDIT" }, ({ id, name }) => ({
      ...state,
      editingId: id,
      editValue: name,
    }))
    .with({ type: "SET_EDIT_VALUE" }, ({ value }) => ({
      ...state,
      editValue: value,
    }))
    .with({ type: "CANCEL_EDIT" }, { type: "FINISH_EDIT" }, () => ({
      ...state,
      editingId: null,
    }))
    .with({ type: "REQUEST_DELETE" }, ({ id, name }) => ({
      ...state,
      deleteConfirmId: id,
      deleteConfirmName: name,
    }))
    .with({ type: "START_DELETING" }, () => ({
      ...state,
      deletingId: state.deleteConfirmId,
    }))
    .with({ type: "FINISH_DELETE" }, () => ({
      ...state,
      deletingId: null,
      deleteConfirmId: null,
    }))
    .otherwise(() => state);
}
