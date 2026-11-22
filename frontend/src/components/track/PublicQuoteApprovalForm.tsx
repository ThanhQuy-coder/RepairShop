import { useState } from 'react';
import { Button, ConfirmDialog, ErrorMessage, Input } from '../common';
import { useToast } from '../../hooks/useToast';
import { ticketService } from '../../services/ticketService';
import { useAuthStore } from '../../store/authStore';
import { extractApiError } from '../../utils/apiError';
import styles from '../quote/QuoteApprovalForm.module.css';

interface PublicQuoteApprovalFormProps {
  ticketCode: string;
  quoteId: string;
  onDecided: () => void;
}

export default function PublicQuoteApprovalForm({
  ticketCode,
  quoteId,
  onDecided,
}: PublicQuoteApprovalFormProps) {
  const role = useAuthStore((state) => state.role);
  const isCustomer = role === 'Customer';

  const [phone, setPhone] = useState('');
  const [rejectReason, setRejectReason] = useState('');
  const [showRejectForm, setShowRejectForm] = useState(false);
  const [showApproveConfirm, setShowApproveConfirm] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const { showSuccess } = useToast();

  const validatePhoneIfRequired = (): boolean => {
    if (!isCustomer && !phone.trim()) {
      setErrorMessage('Vui lòng nhập số điện thoại đã đăng ký trên phiếu để xác nhận.');
      return false;
    }
    return true;
  };

  const handleOpenApproveConfirm = () => {
    if (!validatePhoneIfRequired()) return;
    setErrorMessage(null);
    setShowApproveConfirm(true);
  };

  const handleApprove = async () => {
    if (!validatePhoneIfRequired()) {
      setShowApproveConfirm(false);
      return;
    }
    setErrorMessage(null);
    setIsSubmitting(true);
    try {
      await ticketService.approvePublicQuote(ticketCode, quoteId, phone);
      showSuccess('Đã đồng ý báo giá. Cửa hàng sẽ tiến hành sửa chữa.');
      onDecided();
    } catch (err) {
      setErrorMessage(extractApiError(err).message);
    } finally {
      setIsSubmitting(false);
      setShowApproveConfirm(false);
    }
  };

  const handleReject = async () => {
    if (!validatePhoneIfRequired()) return;
    if (!rejectReason.trim()) {
      setErrorMessage('Vui lòng nhập lý do từ chối.');
      return;
    }
    setErrorMessage(null);
    setIsSubmitting(true);
    try {
      await ticketService.rejectPublicQuote(ticketCode, quoteId, rejectReason.trim(), phone);
      showSuccess('Đã từ chối báo giá.');
      onDecided();
    } catch (err) {
      setErrorMessage(extractApiError(err).message);
    } finally {
      setIsSubmitting(false);
    }
  };

  const phoneInput = (
    <div style={{ marginBottom: 14 }}>
      <Input
        name="confirmPhone"
        type="tel"
        label={
          isCustomer
            ? 'Số điện thoại xác nhận (không bắt buộc nếu là phiếu của bạn)'
            : 'Số điện thoại xác nhận *'
        }
        placeholder="VD: 0901234567"
        value={phone}
        onChange={(event) => setPhone(event.target.value)}
        disabled={isSubmitting}
      />
    </div>
  );

  if (showRejectForm) {
    return (
      <div style={{ width: '100%' }}>
        {errorMessage && <ErrorMessage message={errorMessage} />}
        {phoneInput}
        <label className={styles.label}>Lý do từ chối *</label>
        <textarea
          className={styles.textarea}
          rows={3}
          value={rejectReason}
          onChange={(event) => setRejectReason(event.target.value)}
          placeholder="VD: Giá quá cao so với thị trường, tôi muốn mang đi nơi khác..."
          disabled={isSubmitting}
        />
        <div className={styles.buttonRow}>
          <Button
            variant="secondary"
            onClick={() => {
              setErrorMessage(null);
              setShowRejectForm(false);
            }}
            disabled={isSubmitting}
          >
            Quay lại
          </Button>
          <Button variant="danger" onClick={handleReject} isLoading={isSubmitting}>
            Xác nhận từ chối
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div style={{ width: '100%' }}>
      {errorMessage && <ErrorMessage message={errorMessage} />}
      {phoneInput}
      <div className={styles.buttonRow}>
        <Button
          variant="danger"
          onClick={() => {
            setErrorMessage(null);
            setShowRejectForm(true);
          }}
          disabled={isSubmitting}
        >
          Từ chối
        </Button>
        <Button onClick={handleOpenApproveConfirm} disabled={isSubmitting}>
          Đồng ý báo giá
        </Button>
      </div>

      <ConfirmDialog
        isOpen={showApproveConfirm}
        title="Xác nhận đồng ý báo giá"
        message="Sau khi đồng ý, cửa hàng sẽ bắt đầu tiến hành sửa chữa theo báo giá này. Bạn chắc chắn chứ?"
        confirmLabel="Đồng ý"
        isLoading={isSubmitting}
        onConfirm={handleApprove}
        onCancel={() => setShowApproveConfirm(false)}
      />
    </div>
  );
}
