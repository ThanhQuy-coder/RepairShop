import { Badge } from '../common';
import styles from './QuoteCard.module.css';

interface QuoteCardQuote {
  id: string;
  description: string;
  totalAmount: number;
  status: string;
  createdAt: string;
  rejectReason?: string | null;
  items: {
    id: string;
    itemType: string;
    description: string;
    quantity: number;
    unitPrice: number;
    subtotal: number;
  }[];
}

interface QuoteCardProps {
  quote: QuoteCardQuote;
  children?: React.ReactNode; // slot cho action (QuoteApprovalForm) — chỉ Customer mới truyền vào
}

const STATUS_VARIANT: Record<string, 'default' | 'success' | 'warning' | 'danger'> = {
  Pending: 'default',
  Approved: 'success',
  Rejected: 'danger',
  QuoteRejected: 'danger',
  NeedsRequote: 'warning',
};

const STATUS_LABEL: Record<string, string> = {
  Pending: 'Đang chờ xác nhận',
  Approved: 'Đã đồng ý',
  Rejected: 'Đã từ chối',
  QuoteRejected: 'Đã từ chối - chờ báo giá lại',
  NeedsRequote: 'Cần báo giá lại',
};

const ITEM_TYPE_LABEL: Record<string, string> = { Service: 'Dịch vụ', Part: 'Linh kiện' };

export default function QuoteCard({ quote, children }: QuoteCardProps) {
  return (
    <div className={styles.card}>
      <div className={styles.header}>
        <div>
          <h4 className={styles.title}>{quote.description}</h4>
          <span className={styles.createdAt}>
            Ngày tạo: {new Date(quote.createdAt).toLocaleDateString('vi-VN')}
          </span>
        </div>
        <Badge variant={STATUS_VARIANT[quote.status] ?? 'default'}>
          {STATUS_LABEL[quote.status] ?? quote.status}
        </Badge>
      </div>

      {/* Diagnosis + Services + Parts + Quantity + Price = Total — đúng bố cục mentor yêu cầu */}
      <div className={styles.tableWrapper}>
        <table className={styles.itemsTable}>
          <thead>
            <tr>
              <th>Hạng mục</th>
              <th className={styles.colType}>Loại</th>
              <th className={styles.colNum}>SL</th>
              <th className={styles.colNum}>Đơn giá</th>
              <th className={styles.colNum}>Thành tiền</th>
            </tr>
          </thead>
          <tbody>
            {quote.items.map((item) => (
              <tr key={item.id}>
                <td>{item.description}</td>
                <td className={styles.colType}>{ITEM_TYPE_LABEL[item.itemType] ?? item.itemType}</td>
                <td className={styles.colNum}>{item.quantity}</td>
                <td className={styles.colNum}>{item.unitPrice.toLocaleString('vi-VN')}đ</td>
                <td className={styles.colNum}>{item.subtotal.toLocaleString('vi-VN')}đ</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <td colSpan={4} className={styles.totalLabel}>Tổng cộng</td>
              <td className={styles.totalValue}>{quote.totalAmount.toLocaleString('vi-VN')}đ</td>
            </tr>
          </tfoot>
        </table>
      </div>

      {quote.rejectReason && (quote.status === 'QuoteRejected' || quote.status === 'Rejected') && (
        <p style={{ marginTop: 12, fontSize: 'var(--font-size-sm)', color: 'var(--color-danger, #b91c1c)' }}>
          Lý do từ chối: {quote.rejectReason}
        </p>
      )}

      {children && <div className={styles.actionsSlot}>{children}</div>}
    </div>
  );
}