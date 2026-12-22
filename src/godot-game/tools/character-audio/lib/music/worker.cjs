'use strict';

// Renders one piece in its own thread and sends back its samples.

const {parentPort, workerData} = require('node:worker_threads');
const {render} = require('./render.cjs');
const {pieces} = require('./score.cjs');

const {channels, samples, rate} = render(pieces[workerData]);
parentPort.postMessage({channels, samples, rate}, channels.map((channel) => channel.buffer));
