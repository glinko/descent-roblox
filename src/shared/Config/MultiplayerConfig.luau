--!strict

return table.freeze({
	InputSendRate = 30,
	StateSendRate = 20,
	StateStaleAfter = 0.3,
	InputRateLimit = 45,
	InputBurst = 8,
	InputStaleAfter = 0.2,
	MaxInputSequence = 9_007_199_254_740_991,
	MaxRotationInputMultiplier = 2,
})
