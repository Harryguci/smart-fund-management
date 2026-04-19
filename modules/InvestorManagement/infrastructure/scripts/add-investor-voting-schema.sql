-- ============================================================================
-- Investor Voting System Schema
-- ============================================================================
-- This script adds investor voting capabilities to the FundBalanceService
-- for Member Fund governance features.
-- ============================================================================

\c sfms_fund_balance;

-- ============================================================================
-- Investor Voting Proposals
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_voting_proposals (
    proposal_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    fund_id VARCHAR(100) NOT NULL,
    title VARCHAR(500) NOT NULL,
    description TEXT NOT NULL,
    proposal_type VARCHAR(50) NOT NULL CHECK (proposal_type IN (
        'FUND_MANAGER_CHANGE',
        'INVESTMENT_STRATEGY_CHANGE', 
        'FEE_STRUCTURE_MODIFICATION',
        'FUND_LIQUIDATION',
        'GENERAL_RESOLUTION'
    )),
    voting_method VARCHAR(30) NOT NULL CHECK (voting_method IN (
        'ONE_INVESTOR_ONE_VOTE',
        'CERTIFICATE_WEIGHTED',
        'HYBRID_QUORUM'
    )),
    voting_threshold_percent NUMERIC(5,2) NOT NULL DEFAULT 50.00,
    quorum_percent NUMERIC(5,2) NOT NULL DEFAULT 50.00,
    created_by UUID NOT NULL,
    created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    voting_start_utc TIMESTAMPTZ NOT NULL,
    voting_end_utc TIMESTAMPTZ NOT NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'DRAFT' CHECK (status IN (
        'DRAFT',
        'PUBLISHED',
        'VOTING_OPEN',
        'VOTING_CLOSED',
        'PASSED',
        'FAILED',
        'CANCELLED'
    )),
    total_eligible_votes NUMERIC(19,6) NULL,
    total_votes_cast NUMERIC(19,6) NULL,
    votes_for NUMERIC(19,6) NULL,
    votes_against NUMERIC(19,6) NULL,
    votes_abstain NUMERIC(19,6) NULL,
    result_calculated_at_utc TIMESTAMPTZ NULL,
    decision_notes TEXT NULL
);

-- ============================================================================
-- Investor Voting Options
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_voting_options (
    option_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    proposal_id UUID NOT NULL REFERENCES fund_balance.investor_voting_proposals(proposal_id) ON DELETE CASCADE,
    option_value VARCHAR(50) NOT NULL CHECK (option_value IN ('FOR', 'AGAINST', 'ABSTAIN')),
    display_label VARCHAR(100) NOT NULL,
    description TEXT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0
);

-- ============================================================================
-- Investor Votes
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_votes (
    vote_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    proposal_id UUID NOT NULL REFERENCES fund_balance.investor_voting_proposals(proposal_id) ON DELETE CASCADE,
    investor_id UUID NOT NULL,
    option_id UUID NOT NULL REFERENCES fund_balance.investor_voting_options(option_id) ON DELETE CASCADE,
    vote_value VARCHAR(50) NOT NULL CHECK (vote_value IN ('FOR', 'AGAINST', 'ABSTAIN')),
    vote_weight NUMERIC(19,6) NOT NULL DEFAULT 1.000000,
    vote_reason TEXT NULL,
    submitted_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    ip_address INET NULL,
    user_agent TEXT NULL,
    idempotency_key VARCHAR(100) NOT NULL,
    UNIQUE (proposal_id, investor_id)
);

-- ============================================================================
-- Investor Voting Meetings
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_voting_meetings (
    meeting_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    fund_id VARCHAR(100) NOT NULL,
    title VARCHAR(500) NOT NULL,
    description TEXT NULL,
    meeting_type VARCHAR(30) NOT NULL CHECK (meeting_type IN ('VIRTUAL', 'PHYSICAL', 'HYBRID')),
    meeting_date_utc TIMESTAMPTZ NOT NULL,
    duration_minutes INTEGER NOT NULL DEFAULT 60,
    location_details TEXT NULL,
    virtual_meeting_link TEXT NULL,
    organizer_id UUID NOT NULL,
    created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    status VARCHAR(30) NOT NULL DEFAULT 'SCHEDULED' CHECK (status IN (
        'SCHEDULED',
        'IN_PROGRESS',
        'COMPLETED',
        'CANCELLED'
    )),
    total_invited INTEGER NULL,
    total_attended INTEGER NULL
);

-- ============================================================================
-- Investor Meeting Attendance
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_meeting_attendance (
    attendance_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    meeting_id UUID NOT NULL REFERENCES fund_balance.investor_voting_meetings(meeting_id) ON DELETE CASCADE,
    investor_id UUID NOT NULL,
    attendance_status VARCHAR(30) NOT NULL CHECK (attendance_status IN (
        'INVITED',
        'CONFIRMED',
        'ATTENDED',
        'ABSENT',
        'EXCUSED'
    )),
    confirmed_at_utc TIMESTAMPTZ NULL,
    attended_at_utc TIMESTAMPTZ NULL,
    check_in_method VARCHAR(30) NULL CHECK (check_in_method IN ('VIRTUAL', 'PHYSICAL', 'PROXY')),
    proxy_investor_id UUID NULL,
    notes TEXT NULL,
    UNIQUE (meeting_id, investor_id)
);

-- ============================================================================
-- Voting Proposals - Meeting Association
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.meeting_proposals (
    meeting_id UUID NOT NULL REFERENCES fund_balance.investor_voting_meetings(meeting_id) ON DELETE CASCADE,
    proposal_id UUID NOT NULL REFERENCES fund_balance.investor_voting_proposals(proposal_id) ON DELETE CASCADE,
    agenda_item_number INTEGER NOT NULL DEFAULT 0,
    discussion_minutes INTEGER NULL,
    PRIMARY KEY (meeting_id, proposal_id)
);

-- ============================================================================
-- Voting Eligibility (Snapshot at proposal creation)
-- ============================================================================
CREATE TABLE IF NOT EXISTS fund_balance.investor_voting_eligibility (
    eligibility_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    proposal_id UUID NOT NULL REFERENCES fund_balance.investor_voting_proposals(proposal_id) ON DELETE CASCADE,
    investor_id UUID NOT NULL,
    is_eligible BOOLEAN NOT NULL DEFAULT TRUE,
    eligibility_reason TEXT NULL,
    certificate_units NUMERIC(19,6) NOT NULL DEFAULT 0.000000,
    vote_weight NUMERIC(19,6) NOT NULL DEFAULT 1.000000,
    snapshot_taken_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (proposal_id, investor_id)
);

-- ============================================================================
-- Indexes
-- ============================================================================
CREATE INDEX IF NOT EXISTS ix_voting_proposals_fund_status 
    ON fund_balance.investor_voting_proposals (fund_id, status, voting_end_utc DESC);

CREATE INDEX IF NOT EXISTS ix_voting_proposals_voting_period 
    ON fund_balance.investor_voting_proposals (voting_start_utc, voting_end_utc);

CREATE INDEX IF NOT EXISTS ix_investor_votes_proposal_investor 
    ON fund_balance.investor_votes (proposal_id, investor_id);

CREATE INDEX IF NOT EXISTS ix_investor_votes_idempotency 
    ON fund_balance.investor_votes (idempotency_key);

CREATE INDEX IF NOT EXISTS ix_voting_meetings_fund_date 
    ON fund_balance.investor_voting_meetings (fund_id, meeting_date_utc DESC);

CREATE INDEX IF NOT EXISTS ix_meeting_attendance_meeting_investor 
    ON fund_balance.investor_meeting_attendance (meeting_id, investor_id);

CREATE INDEX IF NOT EXISTS ix_voting_eligibility_proposal 
    ON fund_balance.investor_voting_eligibility (proposal_id);

-- ============================================================================
-- Constraints
-- ============================================================================
ALTER TABLE fund_balance.investor_voting_proposals 
    ADD CONSTRAINT chk_voting_dates 
    CHECK (voting_end_utc > voting_start_utc);

ALTER TABLE fund_balance.investor_voting_proposals 
    ADD CONSTRAINT chk_voting_threshold 
    CHECK (voting_threshold_percent BETWEEN 0 AND 100);

ALTER TABLE fund_balance.investor_voting_proposals 
    ADD CONSTRAINT chk_quorum_percent 
    CHECK (quorum_percent BETWEEN 0 AND 100);

-- ============================================================================
-- Comments
-- ============================================================================
COMMENT ON TABLE fund_balance.investor_voting_proposals IS 'Investor voting proposals for Member Fund governance decisions';
COMMENT ON TABLE fund_balance.investor_voting_options IS 'Voting options available for each proposal';
COMMENT ON TABLE fund_balance.investor_votes IS 'Individual investor votes cast on proposals';
COMMENT ON TABLE fund_balance.investor_voting_meetings IS 'Investor meetings for fund governance';
COMMENT ON TABLE fund_balance.investor_meeting_attendance IS 'Investor attendance records for meetings';
COMMENT ON TABLE fund_balance.meeting_proposals IS 'Association between meetings and voting proposals';
COMMENT ON TABLE fund_balance.investor_voting_eligibility IS 'Snapshot of investor voting eligibility at proposal creation time';

-- ============================================================================
-- Grant Permissions
-- ============================================================================
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_voting_proposals TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_voting_options TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_votes TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_voting_meetings TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_meeting_attendance TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.meeting_proposals TO sfms;
GRANT SELECT, INSERT, UPDATE, DELETE ON fund_balance.investor_voting_eligibility TO sfms;

GRANT SELECT ON fund_balance.investor_voting_proposals TO sfms_readonly;
GRANT SELECT ON fund_balance.investor_voting_options TO sfms_readonly;
GRANT SELECT ON fund_balance.investor_votes TO sfms_readonly;
GRANT SELECT ON fund_balance.investor_voting_meetings TO sfms_readonly;
GRANT SELECT ON fund_balance.investor_meeting_attendance TO sfms_readonly;
GRANT SELECT ON fund_balance.meeting_proposals TO sfms_readonly;
GRANT SELECT ON fund_balance.investor_voting_eligibility TO sfms_readonly;