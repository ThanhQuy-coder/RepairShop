import { useCallback, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { ticketService } from '../../services/ticketService';
import { extractApiError } from '../../utils/apiError';
import type { PublicTicketTracking } from '../../types/ticket.types';
import { Loading, ErrorMessage } from '../../components/common';
import TrackSearchBox from '../../components/track/TrackSearchBox';
import PublicTrackingTimeline from '../../components/track/PublicTrackingTimeline';
import PublicQuoteApprovalForm from '../../components/track/PublicQuoteApprovalForm';
import QuoteCard from '../../components/quote/QuoteCard';
import styles from './TrackTicketPage.module.css';
import { STATUS_ICON } from '../../constants/ticketStatus';

export default function TrackTicketPage() {
  const { ticketCode } = useParams<{ ticketCode: string }>();

  const [data, setData] = useState<PublicTicketTracking | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const loadTracking = useCallback(() => {
    if (!ticketCode) {
      setData(null);
      setErrorMessage(null);
      setIsLoading(false);
      return;
    }

    setIsLoading(true);
    setErrorMessage(null);
    ticketService
      .trackByCode(ticketCode.trim().toUpperCase())
      .then(setData)
      .catch((err) => {
        // Backend cố tình trả message CHUNG CHUNG cho mọi lỗi tra cứu (Task 4.15, Tuần 4) —
        // không tiết lộ "mã không tồn tại" khác với "mã tồn tại nhưng có lỗi khác", tránh dò mã hàng loạt.
        setErrorMessage(extractApiError(err).message);
        setData(null);
      })
      .finally(() => setIsLoading(false));
  }, [ticketCode]);

  useEffect(() => {
    loadTracking();
  }, [loadTracking]);

  // Chưa nhập mã — hiện form tìm kiếm
  if (!ticketCode) {
    return <TrackSearchBox />;
  }

  if (isLoading) return <Loading message="Đang tra cứu..." />;

  if (errorMessage || !data) {
    return (
      <div className={styles.wrapper}>
        <TrackSearchBox initialValue={ticketCode} />
        <ErrorMessage message={errorMessage ?? '...'} onRetry={loadTracking} />{' '}
      </div>
    );
  }

  const latestQuote = data.latestQuote ?? null;
  const canRespondQuote =
    data.status === 'WAITING_APPROVAL' && latestQuote?.status === 'Pending';
  const isQuoteRejectedAwaitingRequote =
    data.status === 'WAITING_APPROVAL' &&
    (latestQuote?.status === 'QuoteRejected' || latestQuote?.status === 'NeedsRequote');

  return (
    <div className={styles.wrapper}>
      <TrackSearchBox initialValue={ticketCode} />

      <div className={styles.resultCard}>
        <div className={styles.deviceHeader}>
          <span className={styles.deviceLabel}>{data.deviceLabel}</span>
          <span className={styles.ticketCode}>
            Mã phiếu: <strong>{data.ticketCode}</strong>
          </span>
        </div>

        <div className={styles.statusBanner}>
          <span className={styles.statusIcon}>{STATUS_ICON[data.status] ?? '📋'}</span>
          <span className={styles.statusText}>{data.statusLabel}</span>
        </div>

        <PublicTrackingTimeline currentStatus={data.status} statusHistory={data.statusHistory} />

        {latestQuote && (
          <section className={styles.quoteSection}>
            <h3 className={styles.quoteSectionTitle}>Báo giá sửa chữa</h3>
            <QuoteCard quote={latestQuote}>
              {canRespondQuote ? (
                <PublicQuoteApprovalForm
                  ticketCode={data.ticketCode}
                  quoteId={latestQuote.id}
                  onDecided={loadTracking}
                />
              ) : undefined}
            </QuoteCard>
            {isQuoteRejectedAwaitingRequote && (
              <p className={styles.quoteNotice}>
                Bạn đã từ chối báo giá này. Cửa hàng sẽ liên hệ hoặc gửi lại báo giá mới.
              </p>
            )}
          </section>
        )}

        {data.estimatedCompletion && (
          <p className={styles.estimate}>
            Dự kiến hoàn thành: {new Date(data.estimatedCompletion).toLocaleDateString('vi-VN')}
          </p>
        )}
      </div>
    </div>
  );
}
