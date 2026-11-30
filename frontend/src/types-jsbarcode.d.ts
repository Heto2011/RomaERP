declare module "jsbarcode" {
  const JsBarcode: (target: unknown, text: string, options?: Record<string, unknown>) => void;
  export default JsBarcode;
}
