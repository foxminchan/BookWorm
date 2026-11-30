import * as v from "valibot";

export const orderStatusSchema = v.picklist(["New", "Cancelled", "Completed"]);
