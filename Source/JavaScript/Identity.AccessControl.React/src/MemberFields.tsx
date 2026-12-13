// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TextInput } from '@cratis/components/Common';
import { labels } from './labels.js';
import { MemberInput } from './MemberInput.js';

/**
 * Props for {@link MemberFields}.
 */
export interface MemberFieldsProps {
    /** The member typed so far. */
    value: MemberInput;

    /** Called with the member as typed. */
    onChange: (member: MemberInput) => void;
}

/**
 * The fields that name a member: identity provider and subject.
 */
export const MemberFields = ({ value, onChange }: MemberFieldsProps) => (
    <>
        <label className='access-control-field'>
            <span>{labels.common.identityProvider}</span>
            <TextInput aria-label={labels.common.identityProvider} value={value.identityProvider} onChange={identityProvider => onChange({ ...value, identityProvider })} autoComplete='off' />
        </label>
        <label className='access-control-field'>
            <span>{labels.common.subject}</span>
            <TextInput aria-label={labels.common.subject} value={value.subject} onChange={subject => onChange({ ...value, subject })} autoComplete='off' />
        </label>
    </>
);
