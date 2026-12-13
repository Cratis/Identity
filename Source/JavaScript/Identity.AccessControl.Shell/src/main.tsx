// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import 'reflect-metadata';
import '@cratis/components/styles';
import '@cratis/identity.access-control.react/styles';
import './shell.css';
import { createRoot } from 'react-dom/client';
import { Shell } from './Shell';

createRoot(document.getElementById('root')!).render(<Shell />);
