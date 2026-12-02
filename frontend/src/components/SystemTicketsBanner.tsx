import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { SystemSupportApi } from "../api/services";

/** A red note at the top of console pages when customers' support tickets are waiting for a reply (status Open). Shows nothing without the key. */
export default function SystemTicketsBanner({ systemKey }: { systemKey: string }) {
  const [open, setOpen] = useState(0);
  useEffect(() => {
    if (!systemKey.trim()) { setOpen(0); return; }
    let cancelled = false;
    SystemSupportApi.getAllTickets(systemKey, "Open")
      .then((r) => { if (!cancelled) setOpen(r.data.length); })
      .catch(() => { if (!cancelled) setOpen(0); });
    return () => { cancelled = true; };
  }, [systemKey]);
  if (open === 0) return null;
  return (
    <div className="alert-error" style={{ marginTop: 16 }}>
      {open} support ticket{open > 1 ? "s" : ""} waiting for your reply — <Link to="/system/support-tickets">open the inbox</Link>
    </div>
  );
}
