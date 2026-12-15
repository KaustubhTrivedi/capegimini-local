/** Component styles shared by the attendance pages (global styles.scss covers forms, panels and tables). */
export const attendanceStyles = `
  .badge { display: inline-block; padding: 0.15rem 0.55rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
  .badge.Pending { background: #fff4d6; color: #7a5200; }
  .badge.Approved { background: #e1f5e8; color: #17603a; }
  .badge.Rejected { background: #fde8e9; color: #a12027; }
  .toolbar { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: end; }
  .toolbar label { min-width: 10rem; }
  .muted { color: #5b6878; font-size: 0.85rem; font-weight: 400; }
  .num { text-align: right; }
  tfoot td { font-weight: 600; background: #f7f9fc; }
  td input { width: 100%; min-width: 10rem; }
`;
